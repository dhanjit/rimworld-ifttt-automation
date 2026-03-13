using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers based on the average colony mood.
    /// More holistic than per-pawn Trigger_PawnMoodLow — checks overall colony health.
    /// </summary>
    public class Trigger_ColonyMood : AutomationTrigger
    {
        public CountComparator comparator = CountComparator.AtMost;
        public float threshold = 0.4f; // 0-1 scale

        public override string Label => "Colony average mood";

        public override string Description
        {
            get
            {
                string comp = comparator == CountComparator.AtLeast ? "≥"
                    : comparator == CountComparator.AtMost ? "≤" : "=";
                return $"Average colony mood {comp} {threshold * 100:F0}%";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 70f;

        public override bool IsTriggered(Map map)
        {
            var colonists = map.mapPawns.FreeColonistsSpawned
                .Where(p => !p.Dead && p.needs?.mood != null)
                .ToList();

            if (colonists.Count == 0) return false;

            float avg = colonists.Average(p => p.needs.mood.CurLevelPercentage);

            switch (comparator)
            {
                case CountComparator.AtLeast: return avg >= threshold;
                case CountComparator.AtMost:  return avg <= threshold;
                case CountComparator.Exactly: return Mathf.Abs(avg - threshold) < 0.05f;
                default: return false;
            }
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            Rect row = listing.GetRect(24f);
            float w = row.width / 3f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "≥ At least",
                comparator == CountComparator.AtLeast, () => comparator = CountComparator.AtLeast);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "≤ At most",
                comparator == CountComparator.AtMost, () => comparator = CountComparator.AtMost);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "= Exactly",
                comparator == CountComparator.Exactly, () => comparator = CountComparator.Exactly);

            float display = threshold * 100f;
            string buf = display.ToString("F0");
            listing.TextFieldNumericLabeled("Mood threshold (%): ", ref display, ref buf, 0f, 100f);
            threshold = display / 100f;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref comparator, "comparator", CountComparator.AtMost);
            Scribe_Values.Look(ref threshold, "threshold", 0.4f);
        }
    }
}
