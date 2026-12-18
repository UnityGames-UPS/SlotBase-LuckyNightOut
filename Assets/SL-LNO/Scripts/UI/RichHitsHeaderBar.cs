using System;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Controls the Rich Hits Scatter Bonus Table header bar anchored above the 5x3 slot frame.
/// Displays tiers 9+, 8, 7, 6, 5 left-to-right, scales with Total Bet, pulses the
/// highest achieved tier on scatter wins (5-9+), and swaps visibility during Wheel Bonus.
/// </summary>
public class RichHitsHeaderBar : MonoBehaviour
{
    [Serializable]
    public class TierSlotUI
    {
        [Tooltip("Scatter symbol count for this tier (9, 8, 7, 6, or 5).")]
        public int tierCount = 5;

        [Tooltip("Optional root Transform of this tier module (used for win pulse animation).")]
        public RectTransform moduleRoot;

        [Tooltip("TMP_Text displaying the formatted currency payout value.")]
        public TMP_Text valueText;

        [NonSerialized] public Vector3 initialScale = Vector3.one;
        [NonSerialized] public bool initialized;
    }

    [Header("Configuration")]
    [SerializeField] private RichHitsTierConfig tierConfig;

    [Tooltip("When enabled and the TMP_Text has a Sprite Asset assigned, formats digits/dot/comma as <sprite=X> tags.")]
    [SerializeField] private bool useSpriteFont = true;

    [Header("Tier Modules (Left to Right: 9, 8, 7, 6, 5)")]
    [SerializeField] private List<TierSlotUI> tierSlots = new List<TierSlotUI>(5);

    [Header("Win Pulse Animation")]
    [SerializeField] private float pulseScale = 1.12f;
    [SerializeField] private float pulseDuration = 0.35f;

    private static readonly Dictionary<int, decimal> DefaultMultipliers = new Dictionary<int, decimal>
    {
        { 9, 1000m },
        { 8, 500m },
        { 7, 75m },
        { 6, 30m },
        { 5, 8m },
        { 4, 3m },
        { 3, 1m }
    };

    private readonly Dictionary<int, RichHitsTierConfig.TierEntry> activeTiers = new Dictionary<int, RichHitsTierConfig.TierEntry>();
    private readonly Dictionary<int, decimal> progressiveOverrides = new Dictionary<int, decimal>();
    private readonly List<Tween> activeTweens = new List<Tween>();

    private decimal currentDisplayedBet;
    private bool isBetLocked;

    private void Awake()
    {
        InitializeSlots();
        RebuildTierLookup(null);
    }

    private void OnDestroy()
    {
        KillActiveTweens();
    }

    private void InitializeSlots()
    {
        foreach (TierSlotUI slot in tierSlots)
        {
            if (slot == null || slot.initialized) continue;

            if (slot.moduleRoot != null)
            {
                slot.initialScale = slot.moduleRoot.localScale;
            }

            slot.initialized = true;
        }
    }

    /// <summary>
    /// Applies server-sent Rich Hits payout multipliers if available, falling back to
    /// the local ScriptableObject or spec defaults.
    /// </summary>
    internal void ApplyServerConfig(RichHitsJackpotFeature serverFeature, double currentTotalBet)
    {
        RebuildTierLookup(serverFeature);
        if (!isBetLocked)
        {
            RefreshBetValues(currentTotalBet);
        }
    }

    /// <summary>
    /// Updates all 5 header values when Total Bet changes in the Base Game.
    /// Ignored while locked (during an active spin or Free Games).
    /// </summary>
    internal void OnBetChanged(double totalBet, bool lockActive)
    {
        if (lockActive || isBetLocked) return;
        RefreshBetValues(totalBet);
    }

    /// <summary>
    /// Locks displayed values during Free Games to the triggering spin's Total Bet.
    /// </summary>
    internal void LockForFreeGames(double triggeringTotalBet)
    {
        RefreshBetValues(triggeringTotalBet);
        isBetLocked = true;
    }

    /// <summary>
    /// Unlocks bet updates after Free Games end and restores the active Total Bet values.
    /// </summary>
    internal void UnlockAfterFreeGames(double currentTotalBet)
    {
        isBetLocked = false;
        RefreshBetValues(currentTotalBet);
    }

    /// <summary>
    /// Clears any active win pulse when a new spin begins.
    /// </summary>
    internal void OnSpinStarted()
    {
        ClearHighlight();
    }

    /// <summary>
    /// Evaluates qualifying scatter symbols on the 5x3 grid when reels stop and
    /// pulses the single highest achieved tier (5 to 9+).
    /// Returns the resolved payout amount for the achieved tier (0 if count &lt; 3).
    /// </summary>
    internal decimal OnReelsStopped(
        List<List<int>> matrix,
        bool isFreeGames,
        int richHitsSymbolId,
        int richWildSymbolId,
        RichHitsResultData serverRichHits = null)
    {
        ClearHighlight();

        int scatterCount = CountQualifyingScatters(matrix, isFreeGames, richHitsSymbolId, richWildSymbolId);
        if (serverRichHits != null && serverRichHits.triggered && serverRichHits.count > scatterCount)
        {
            scatterCount = serverRichHits.count;
        }

        if (scatterCount < 3) return 0m;

        int clampedTier = Mathf.Min(scatterCount, 9);
        if (clampedTier >= 5)
        {
            HighlightTier(clampedTier);
        }

        return GetTierPayout(clampedTier, currentDisplayedBet);
    }

    /// <summary>
    /// Updates a progressive meter override for a tier configured with isProgressive = true.
    /// </summary>
    internal void SetProgressiveTierValue(int tierCount, decimal progressiveValue)
    {
        progressiveOverrides[tierCount] = progressiveValue;
        if (!isBetLocked)
        {
            RefreshBetValues((double)currentDisplayedBet);
        }
    }

    internal void RefreshBetValues(double totalBet)
    {
        InitializeSlots();
        currentDisplayedBet = Convert.ToDecimal(Math.Max(0.0, totalBet));

        foreach (TierSlotUI slot in tierSlots)
        {
            if (slot == null || slot.valueText == null) continue;

            decimal displayValue = GetTierPayout(slot.tierCount, currentDisplayedBet);
            string formatted = SlotTextUtility.FormatCurrencyValue(displayValue);
            slot.valueText.text = (useSpriteFont && slot.valueText.spriteAsset != null)
                ? SlotTextUtility.ToSpriteTags(formatted)
                : formatted;
        }
    }

    internal decimal GetTierPayout(int tierCount, decimal totalBet)
    {
        int clampedTier = Mathf.Min(tierCount, 9);
        if (clampedTier < 3) return 0m;

        if (activeTiers.TryGetValue(clampedTier, out RichHitsTierConfig.TierEntry entry))
        {
            if (entry.isProgressive &&
                (double)totalBet >= entry.minQualifyingBet &&
                progressiveOverrides.TryGetValue(clampedTier, out decimal progValue))
            {
                return progValue;
            }

            return totalBet * Convert.ToDecimal(entry.multiplier);
        }

        return DefaultMultipliers.TryGetValue(clampedTier, out decimal mult)
            ? totalBet * mult
            : 0m;
    }

    private void RebuildTierLookup(RichHitsJackpotFeature serverFeature)
    {
        activeTiers.Clear();

        if (tierConfig != null && tierConfig.Tiers != null)
        {
            foreach (RichHitsTierConfig.TierEntry entry in tierConfig.Tiers)
            {
                if (entry == null) continue;
                activeTiers[entry.symbolCount] = new RichHitsTierConfig.TierEntry
                {
                    symbolCount = entry.symbolCount,
                    multiplier = entry.multiplier,
                    shownOnHeaderBar = entry.shownOnHeaderBar,
                    isProgressive = entry.isProgressive,
                    minQualifyingBet = entry.minQualifyingBet
                };
            }
        }
        else
        {
            foreach (KeyValuePair<int, decimal> kvp in DefaultMultipliers)
            {
                activeTiers[kvp.Key] = new RichHitsTierConfig.TierEntry
                {
                    symbolCount = kvp.Key,
                    multiplier = (double)kvp.Value,
                    shownOnHeaderBar = kvp.Key >= 5
                };
            }
        }

        if (serverFeature != null && serverFeature.payouts != null)
        {
            foreach (KeyValuePair<string, double> kvp in serverFeature.payouts)
            {
                if (int.TryParse(kvp.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                {
                    int clamped = Mathf.Min(count, 9);
                    if (activeTiers.TryGetValue(clamped, out RichHitsTierConfig.TierEntry existing))
                    {
                        existing.multiplier = kvp.Value;
                    }
                    else
                    {
                        activeTiers[clamped] = new RichHitsTierConfig.TierEntry
                        {
                            symbolCount = clamped,
                            multiplier = kvp.Value,
                            shownOnHeaderBar = clamped >= 5
                        };
                    }
                }
            }
        }
    }

    private static int CountQualifyingScatters(
        List<List<int>> matrix,
        bool isFreeGames,
        int richHitsSymbolId,
        int richWildSymbolId)
    {
        if (matrix == null) return 0;

        int count = 0;
        for (int col = 0; col < matrix.Count; col++)
        {
            List<int> column = matrix[col];
            if (column == null) continue;

            for (int row = 0; row < column.Count; row++)
            {
                int symbolId = column[row];
                if (symbolId == richHitsSymbolId || (isFreeGames && symbolId == richWildSymbolId))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private void HighlightTier(int tierCount)
    {
        foreach (TierSlotUI slot in tierSlots)
        {
            if (slot == null) continue;

            if (slot.tierCount == tierCount && slot.moduleRoot != null)
            {
                Vector3 targetScale = slot.initialScale * pulseScale;
                Tween tween = slot.moduleRoot
                    .DOScale(targetScale, pulseDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
                activeTweens.Add(tween);
            }
        }
    }

    internal void ClearHighlight()
    {
        KillActiveTweens();

        foreach (TierSlotUI slot in tierSlots)
        {
            if (slot != null && slot.moduleRoot != null)
            {
                slot.moduleRoot.localScale = slot.initialScale;
            }
        }
    }

    private void KillActiveTweens()
    {
        for (int i = 0; i < activeTweens.Count; i++)
        {
            if (activeTweens[i] != null && activeTweens[i].IsActive())
            {
                activeTweens[i].Kill();
            }
        }
        activeTweens.Clear();
    }
}
