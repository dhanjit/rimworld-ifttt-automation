using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers based on crop state in growing zones.
    /// Can check for: crops ready to harvest, crops blighted, crops resting.
    /// </summary>
    public class Trigger_CropState : AutomationTrigger
    {
        public enum CropQuery { ReadyToHarvest, Blighted, Resting, GrowthBelow }

        public CropQuery query = CropQuery.ReadyToHarvest;
        public int threshold = 1; // number of plants matching condition
        public float growthPercent = 0.5f; // for GrowthBelow

        public override string Label => "Crop state";

        public override string Description
        {
            get
            {
                switch (query)
                {
                    case CropQuery.ReadyToHarvest:
                        return $"≥ {threshold} crops ready to harvest";
                    case CropQuery.Blighted:
                        return $"≥ {threshold} crops blighted";
                    case CropQuery.Resting:
                        return $"≥ {threshold} crops resting (season)";
                    case CropQuery.GrowthBelow:
                        return $"≥ {threshold} crops below {growthPercent * 100:F0}% growth";
                    default:
                        return "Crop state check";
                }
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight
        {
            get
            {
                float h = 80f;
                if (query == CropQuery.GrowthBelow) h += 30f;
                return h;
            }
        }

        public override bool IsTriggered(Map map)
        {
            int count = 0;

            foreach (Zone zone in map.zoneManager.AllZones)
            {
                Zone_Growing growZone = zone as Zone_Growing;
                if (growZone == null) continue;

                foreach (Thing thing in growZone.AllContainedThings)
                {
                    Plant plant = thing as Plant;
                    if (plant == null || !plant.Spawned) continue;

                    bool matches = false;
                    switch (query)
                    {
                        case CropQuery.ReadyToHarvest:
                            matches = plant.HarvestableNow;
                            break;
                        case CropQuery.Blighted:
                            matches = plant.Blighted;
                            break;
                        case CropQuery.Resting:
                            matches = !PlantUtility.GrowthSeasonNow(plant.Position, map, plant.def);
                            break;
                        case CropQuery.GrowthBelow:
                            matches = plant.Growth < growthPercent;
                            break;
                    }

                    if (matches)
                    {
                        count++;
                        if (count >= threshold) return true;
                    }
                }
            }

            return false;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            // Query type buttons
            Rect row = listing.GetRect(24f);
            float w = row.width / 4f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "Harvest",
                query == CropQuery.ReadyToHarvest, () => query = CropQuery.ReadyToHarvest);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "Blighted",
                query == CropQuery.Blighted, () => query = CropQuery.Blighted);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "Resting",
                query == CropQuery.Resting, () => query = CropQuery.Resting);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 3, row.y, w, 24f), "Low growth",
                query == CropQuery.GrowthBelow, () => query = CropQuery.GrowthBelow);

            string buf = threshold.ToString();
            listing.TextFieldNumericLabeled("Min plants matching: ", ref threshold, ref buf, 1, 500);

            if (query == CropQuery.GrowthBelow)
            {
                string gbuf = (growthPercent * 100f).ToString("F0");
                float display = growthPercent * 100f;
                listing.TextFieldNumericLabeled("Growth below (%): ", ref display, ref gbuf, 0f, 100f);
                growthPercent = display / 100f;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref query, "query", CropQuery.ReadyToHarvest);
            Scribe_Values.Look(ref threshold, "threshold", 1);
            Scribe_Values.Look(ref growthPercent, "growthPercent", 0.5f);
        }
    }
}
