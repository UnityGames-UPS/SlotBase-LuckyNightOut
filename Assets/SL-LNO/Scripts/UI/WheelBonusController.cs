using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Controls the 20-slice Wheel Bonus board, entry/exit transitions,
/// DOTween wheel rotation, collected slice indicators, and TopBar pop animations.
/// </summary>
public class WheelBonusController : MonoBehaviour
{
    [Serializable]
    public class WheelSliceView
    {
        public TMP_Text creditValueText;
        public GameObject richHitsVisual;
        public TMP_Text richHitsValueText;
        public GameObject collectedObject;
    }

    private const int TotalSlices = 20;

    [Header("Root & Transition")]
    [SerializeField] private GameObject wheelRoot;
    [Tooltip("Assign WheelBonus/Wheel RectTransform so both the wheel board and WheelRing animate up together.")]
    [SerializeField] private RectTransform wheelContainerRect;
    [SerializeField] private float wheelOffscreenOffsetY = -1200f;
    [SerializeField] private float slotFadeDuration = 0.45f;
    [SerializeField] private float wheelSlideInDuration = 2.0f;

    [Header("Main Slot Fade Targets")]
    [SerializeField] private CanvasGroup slotObjectCanvasGroup;
    [SerializeField] private CanvasGroup topJackpotLandscapeCanvasGroup;
    [SerializeField] private CanvasGroup topJackpotPortraitCanvasGroup;
    [SerializeField] private GameObject topBarObject;

    [Header("Wheel Spin")]
    [SerializeField] private Transform wheelSpinTarget;
    [SerializeField] private float sliceAngleOffset = 0f;
    [SerializeField] private bool spinClockwise = true;
    [SerializeField] private int fullSpinsPerTurn = 5;
    [SerializeField] private float spinDuration = 3.5f;
    [SerializeField] private List<WheelSliceView> slices = new List<WheelSliceView>(TotalSlices);

    [Header("TopBar Containers & Values")]
    [SerializeField] private Transform coinContainer;
    [SerializeField] private TMP_Text coinValueText;
    [SerializeField] private Transform richHitContainer;
    [SerializeField] private TMP_Text richHitValueText;

    [Header("TopBar Pop/Bounce Overgrow Tween")]
    [SerializeField] private float popScaleMultiplier = 1.25f;
    [SerializeField] private float popUpDuration = 0.16f;
    [SerializeField] private float popDownDuration = 0.14f;

    private Vector2 wheelContainerRestingPos;
    private bool restingPosCaptured;
    private readonly WaitForSeconds fallbackSpinWait = new WaitForSeconds(0.5f);
    private Vector3 coinInitialScale = Vector3.one;
    private Vector3 richHitInitialScale = Vector3.one;
    private bool containerScalesCaptured;

    private Tween wheelSpinTween;
    private Sequence coinPopSequence;
    private Sequence richHitPopSequence;

    private double runningCoinTotal;
    private int runningRichHitsTotal;
    private readonly HashSet<int> collectedSliceIndices = new HashSet<int>();

    private void Awake()
    {
        CaptureInitialTransforms();
    }

    private void OnDestroy()
    {
        KillTweens();
    }

    private void CaptureInitialTransforms()
    {
        if (!restingPosCaptured && wheelContainerRect != null)
        {
            wheelContainerRestingPos = wheelContainerRect.anchoredPosition;
            restingPosCaptured = true;
        }

        if (!containerScalesCaptured)
        {
            if (coinContainer != null) coinInitialScale = coinContainer.localScale;
            if (richHitContainer != null) richHitInitialScale = richHitContainer.localScale;
            containerScalesCaptured = true;
        }
    }

    /// <summary>
    /// Populates the 20 wheel slices from init or result slice configs.
    /// Pass betMultiplier = totalBet for init configs, or 1.0 for already bet-scaled result configs.
    /// </summary>
    internal void PopulateBoard(List<WheelSliceConfig> sliceConfigs, double betMultiplier = 1.0)
    {
        if (sliceConfigs == null || slices == null) return;

        int count = Mathf.Min(sliceConfigs.Count, slices.Count);
        for (int i = 0; i < count; i++)
        {
            WheelSliceConfig cfg = sliceConfigs[i];
            WheelSliceView view = slices[i];
            if (cfg == null || view == null) continue;

            bool isCredit = string.Equals(cfg.type, "CREDIT", StringComparison.OrdinalIgnoreCase);

            if (view.creditValueText != null)
            {
                view.creditValueText.gameObject.SetActive(isCredit);
                if (isCredit)
                {
                    double cashValue = cfg.value * betMultiplier;
                    view.creditValueText.text = ToSpriteTags(FormatCurrencyValue(cashValue));
                }
            }

            if (view.richHitsVisual != null)
            {
                view.richHitsVisual.SetActive(!isCredit);
            }

            if (view.richHitsValueText != null)
            {
                view.richHitsValueText.gameObject.SetActive(!isCredit);
                if (!isCredit)
                {
                    view.richHitsValueText.text = ToSpriteTags(cfg.count.ToString(CultureInfo.InvariantCulture));
                }
            }
        }
    }

    /// <summary>
    /// Resets collected slice indicators, TopBar totals, and wheel rotation before entry.
    /// </summary>
    internal void ResetForNewBonus(WheelBonusResultData resultData)
    {
        CaptureInitialTransforms();
        KillTweens();

        runningCoinTotal = 0d;
        runningRichHitsTotal = 0;
        collectedSliceIndices.Clear();
        UpdateCoinDisplay();
        UpdateRichHitsDisplay();

        if (slices != null)
        {
            for (int i = 0; i < slices.Count; i++)
            {
                if (slices[i]?.collectedObject != null)
                {
                    slices[i].collectedObject.SetActive(false);
                }
            }
        }

        if (resultData?.wheelSlices != null && resultData.wheelSlices.Count > 0)
        {
            PopulateBoard(resultData.wheelSlices, 1.0);
        }

        if (wheelSpinTarget != null)
        {
            wheelSpinTarget.localEulerAngles = Vector3.zero;
        }

        if (wheelContainerRect != null)
        {
            wheelContainerRect.anchoredPosition = wheelContainerRestingPos + new Vector2(0f, wheelOffscreenOffsetY);
        }
    }

    /// <summary>
    /// Fades out the main slot & top jackpot bar while revealing WheelBonus/TopBar,
    /// then animates WheelRing up from the bottom using DOTween.
    /// </summary>
    internal IEnumerator PlayEntryTransition()
    {
        CaptureInitialTransforms();

        // Activate WheelBonus while main slot fades out so TopBar reveals itself
        if (wheelRoot != null)
        {
            wheelRoot.SetActive(true);
        }

        Sequence fadeSeq = DOTween.Sequence();
        if (slotObjectCanvasGroup != null)
        {
            slotObjectCanvasGroup.alpha = 1f;
            fadeSeq.Join(slotObjectCanvasGroup.DOFade(0f, slotFadeDuration).SetEase(Ease.OutQuad));
        }
        if (topJackpotLandscapeCanvasGroup != null)
        {
            topJackpotLandscapeCanvasGroup.alpha = 1f;
            fadeSeq.Join(topJackpotLandscapeCanvasGroup.DOFade(0f, slotFadeDuration).SetEase(Ease.OutQuad));
        }
        if (topJackpotPortraitCanvasGroup != null)
        {
            topJackpotPortraitCanvasGroup.alpha = 1f;
            fadeSeq.Join(topJackpotPortraitCanvasGroup.DOFade(0f, slotFadeDuration).SetEase(Ease.OutQuad));
        }

        CanvasGroup topBarCanvasGroup = topBarObject != null ? topBarObject.GetComponent<CanvasGroup>() : null;
        if (topBarCanvasGroup != null)
        {
            topBarCanvasGroup.alpha = 1f;
            fadeSeq.Join(topBarCanvasGroup.DOFade(0f, slotFadeDuration).SetEase(Ease.OutQuad));
        }

        if (fadeSeq.Duration() > 0f)
        {
            yield return fadeSeq.WaitForCompletion();
        }

        if (topBarObject != null) topBarObject.SetActive(false);
        else
        {
            fadeSeq.Kill();
        }

        if (wheelContainerRect != null)
        {
            yield return wheelContainerRect
                .DOAnchorPos(wheelContainerRestingPos, wheelSlideInDuration)
                .SetEase(Ease.OutCubic)
                .WaitForCompletion();
        }
    }

    /// <summary>
    /// Spins the wheel via DOTween to land on the specified slice index (0..19).
    /// </summary>
    internal IEnumerator SpinToSlice(int sliceIndex)
    {
        if (wheelSpinTarget == null)
        {
            yield return fallbackSpinWait;
            yield break;
        }

        if (wheelSpinTween != null && wheelSpinTween.IsActive())
        {
            wheelSpinTween.Kill();
        }

        float degreesPerSlice = 360f / TotalSlices;
        float targetAngle = (sliceIndex * degreesPerSlice) + sliceAngleOffset;
        float currentZ = NormalizeAngle(wheelSpinTarget.localEulerAngles.z);
        float targetZ = NormalizeAngle(targetAngle);

        float delta;
        if (spinClockwise)
        {
            // Clockwise rotation decreases Z angle
            delta = -((currentZ - targetZ + 360f) % 360f) - (360f * fullSpinsPerTurn);
        }
        else
        {
            delta = ((targetZ - currentZ + 360f) % 360f) + (360f * fullSpinsPerTurn);
        }

        float endZ = wheelSpinTarget.localEulerAngles.z + delta;

        AudioManager.Instance?.PlayWheelSpin();

        wheelSpinTween = wheelSpinTarget
            .DOLocalRotate(new Vector3(0f, 0f, endZ), spinDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.OutQuart);

        yield return wheelSpinTween.WaitForCompletion();
        AudioManager.Instance?.StopWheelSpin();
    }

    /// <summary>
    /// Activates the slice's collected GameObject and updates TopBar values with a pop/bounce overgrow tween.
    /// </summary>
    internal void ApplySliceCollection(WheelSpinStepData step)
    {
        if (step == null) return;

        // If this slice was already collected (e.g. terminating repeat spin), do not increment counters.
        if (!collectedSliceIndices.Add(step.sliceIndex))
        {
            return;
        }

        if (slices != null && step.sliceIndex >= 0 && step.sliceIndex < slices.Count)
        {
            GameObject collectedObj = slices[step.sliceIndex]?.collectedObject;
            if (collectedObj != null && !collectedObj.activeSelf)
            {
                collectedObj.SetActive(true);
            }
        }

        if (string.Equals(step.sliceType, "CREDIT", StringComparison.OrdinalIgnoreCase))
        {
            double addedCash = step.winInCash > 0d ? step.winInCash : step.creditValue;
            runningCoinTotal += addedCash;
            UpdateCoinDisplay();
            PlayContainerPopTween(coinContainer, coinInitialScale, ref coinPopSequence);
        }
        else if (string.Equals(step.sliceType, "RICH_HITS", StringComparison.OrdinalIgnoreCase))
        {
            runningRichHitsTotal += step.richHitsCount;
            UpdateRichHitsDisplay();
            PlayContainerPopTween(richHitContainer, richHitInitialScale, ref richHitPopSequence);
        }
    }

    /// <summary>
    /// Hides WheelBonus and restores main slot & top jackpot bar visibility (called behind BlackFlim).
    /// </summary>
    internal int GetRandomCollectedSliceIndex()
    {
        if (collectedSliceIndices.Count == 0) return 0;

        int target = UnityEngine.Random.Range(0, collectedSliceIndices.Count);
        int current = 0;
        foreach (int index in collectedSliceIndices)
        {
            if (current == target) return index;
            current++;
        }
        return 0;
    }

    internal void RestoreMainSlotAndHideWheel()
    {
        KillTweens();

        if (wheelRoot != null)
        {
            wheelRoot.SetActive(false);
        }

        if (slotObjectCanvasGroup != null) slotObjectCanvasGroup.alpha = 1f;
        if (topJackpotLandscapeCanvasGroup != null) topJackpotLandscapeCanvasGroup.alpha = 1f;
        if (topJackpotPortraitCanvasGroup != null) topJackpotPortraitCanvasGroup.alpha = 1f;
        if (topBarObject != null)
        {
            CanvasGroup topBarCanvasGroup = topBarObject.GetComponent<CanvasGroup>();
            if (topBarCanvasGroup != null) topBarCanvasGroup.alpha = 1f;
            topBarObject.SetActive(true);
        }
    }

    private void UpdateCoinDisplay()
    {
        if (coinValueText != null)
        {
            coinValueText.text = ToSpriteTags(FormatCurrencyValue(runningCoinTotal));
        }
    }

    private void UpdateRichHitsDisplay()
    {
        if (richHitValueText != null)
        {
            richHitValueText.text = ToSpriteTags(runningRichHitsTotal.ToString(CultureInfo.InvariantCulture));
        }
    }

    private void PlayContainerPopTween(Transform container, Vector3 initialScale, ref Sequence activeSeq)
    {
        if (container == null) return;

        if (activeSeq != null && activeSeq.IsActive())
        {
            activeSeq.Kill();
        }

        container.localScale = initialScale;
        activeSeq = DOTween.Sequence();
        activeSeq.Append(container.DOScale(initialScale * popScaleMultiplier, popUpDuration).SetEase(Ease.OutBack));
        activeSeq.Append(container.DOScale(initialScale, popDownDuration).SetEase(Ease.InOutQuad));
    }

    private void KillTweens()
    {
        if (wheelSpinTween != null && wheelSpinTween.IsActive()) wheelSpinTween.Kill();
        if (coinPopSequence != null && coinPopSequence.IsActive()) coinPopSequence.Kill();
        if (richHitPopSequence != null && richHitPopSequence.IsActive()) richHitPopSequence.Kill();

        if (containerScalesCaptured)
        {
            if (coinContainer != null) coinContainer.localScale = coinInitialScale;
            if (richHitContainer != null) richHitContainer.localScale = richHitInitialScale;
        }
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle < 0f) angle += 360f;
        return angle;
    }

    private static string FormatCurrencyValue(double value)
    {
        return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    private static string ToSpriteTags(string text)
    {
        var sb = new StringBuilder(text.Length * 11);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c >= '0' && c <= '9')
            {
                sb.Append("<sprite=").Append(c).Append('>');
            }
            else if (c == '.')
            {
                sb.Append("<sprite=10>");
            }
            else if (c == ',')
            {
                sb.Append("<sprite=11>");
            }
        }
        return sb.ToString();
    }
}
