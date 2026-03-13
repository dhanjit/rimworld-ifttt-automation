using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Designates buildings of a specific type for deconstruction.
    /// More targeted than generic Action_Designate — filters by building ThingDef.
    /// </summary>
    public class Action_DeconstructBuilding : AutomationAction
    {
        public string buildingDefName = "";
        public int maxCount = 10;

        public override string Label => "Deconstruct building";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (buildingDefName.NullOrEmpty() ? "?" : buildingDefName);
                return $"Deconstruct {name} (max {maxCount})";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 80f;

        public override bool Execute(Map map)
        {
            ThingDef buildingDef = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
            if (buildingDef == null) return false;

            var buildings = map.listerThings.ThingsOfDef(buildingDef)
                .Where(t => t.Spawned && t.Faction == Faction.OfPlayer
                         && t.def.building != null
                         && map.designationManager.DesignationOn(t, DesignationDefOf.Deconstruct) == null)
                .Take(maxCount)
                .ToList();

            if (buildings.Count == 0) return false;

            foreach (Thing building in buildings)
            {
                map.designationManager.AddDesignation(
                    new Designation(building, DesignationDefOf.Deconstruct));
            }

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Building type:");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (buildingDefName.NullOrEmpty() ? "(select)" : buildingDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.building != null && !d.label.NullOrEmpty()
                             && d.building.IsDeconstructible)
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => buildingDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            string buf = maxCount.ToString();
            listing.TextFieldNumericLabeled("Max buildings: ", ref maxCount, ref buf, 1, 100);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref buildingDefName, "buildingDefName", "");
            Scribe_Values.Look(ref maxCount, "maxCount", 10);
        }
    }
}
