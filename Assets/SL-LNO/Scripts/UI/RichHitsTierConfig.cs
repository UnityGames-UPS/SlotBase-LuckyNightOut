using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RichHitsTierConfig", menuName = "SL-LNO/Rich Hits Tier Config")]
public class RichHitsTierConfig : ScriptableObject
{
    [Serializable]
    public class TierEntry
    {
        [Tooltip("Symbol count for this tier (9 represents 9+).")]
        public int symbolCount = 5;

        [Tooltip("Multiplier applied to Total Bet.")]
        public double multiplier = 8.0;

        [Tooltip("Whether this tier is displayed on the 5-slot header bar (tiers 5-9).")]
        public bool shownOnHeaderBar = true;

        [Header("Optional Progressive Hook")]
        public bool isProgressive = false;
        public double minQualifyingBet = 0.0;
    }

    [SerializeField]
    private List<TierEntry> tiers = new List<TierEntry>
    {
        new TierEntry { symbolCount = 9, multiplier = 1000.0, shownOnHeaderBar = true },
        new TierEntry { symbolCount = 8, multiplier = 500.0,  shownOnHeaderBar = true },
        new TierEntry { symbolCount = 7, multiplier = 75.0,   shownOnHeaderBar = true },
        new TierEntry { symbolCount = 6, multiplier = 30.0,   shownOnHeaderBar = true },
        new TierEntry { symbolCount = 5, multiplier = 8.0,    shownOnHeaderBar = true },
        new TierEntry { symbolCount = 4, multiplier = 3.0,    shownOnHeaderBar = false },
        new TierEntry { symbolCount = 3, multiplier = 1.0,    shownOnHeaderBar = false }
    };

    internal IReadOnlyList<TierEntry> Tiers => tiers;
}
