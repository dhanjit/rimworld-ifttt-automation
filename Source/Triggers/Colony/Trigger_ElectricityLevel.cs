using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers based on total stored electricity across all batteries on the map.
    /// Useful for: low power alerts, generator management, power saving automation.
    /// </summary>
    public class Trigger_ElectricityLevel : AutomationTrigger
    {
        public CountComparator comparator = CountComparator.AtMost;
        public float threshold = 500f;

        public override string Label => "Electricity stored";

        public override string Description
        {
            get
            {
                string comp = comparator == CountComparator.AtLeast ? "≥"
                    : comparator == CountComparator.AtMost ? "≤" : "=";
                return $"Stored electricity {comp} {threshold:F0} Wd";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 70f;

        public override bool IsTriggered(Map map)
        {
            float totalStored = 0f;

            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                CompPowerBattery battery = building.TryGetComp<CompPowerBattery>();
                if (battery != null)
                    totalStored += battery.StoredEnergy;
            }

            switch (comparator)
            {
                case CountComparator.AtLeast: return totalStored >= threshold;
                case CountComparator.AtMost:  return totalStored <= threshold;
                case CountComparator.Exactly: return Mathf.Abs(totalStored - threshold) < 1f;
                default: return false;
            }
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            // Comparator buttons
            Rect row = listing.GetRect(24f);
            float w = row.width / 3f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "≥ At least",
                comparator == CountComparator.AtLeast, () => comparator = CountComparator.AtLeast);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "≤ At most",
                comparator == CountComparator.AtMost, () => comparator = CountComparator.AtMost);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "= Exactly",
                comparator == CountComparator.Exactly, () => comparator = CountComparator.Exactly);

            string buf = threshold.ToString("F0");
            listing.TextFieldNumericLabeled("Stored energy (Wd): ", ref threshold, ref buf, 0f, 100000f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref comparator, "comparator", CountComparator.AtMost);
            Scribe_Values.Look(ref threshold, "threshold", 500f);
        }
    }
}
