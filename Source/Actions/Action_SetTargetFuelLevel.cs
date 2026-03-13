using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Sets the target fuel level on refuelable buildings (campfires, generators, etc.).
    /// </summary>
    public class Action_SetTargetFuelLevel : AutomationAction
    {
        public string buildingDefName = "";
        public float targetLevel = 100f;

        public override string Label => "Set target fuel level";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (buildingDefName.NullOrEmpty() ? "?" : buildingDefName);
                return $"Set {name} fuel level → {targetLevel:F0}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            ThingDef buildingDef = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
            if (buildingDef == null) return false;

            var buildings = map.listerThings.ThingsOfDef(buildingDef)
                .Where(t => t.Spawned && t.Faction == Faction.OfPlayer)
                .ToList();

            int changed = 0;
            foreach (Thing building in buildings)
            {
                CompRefuelable comp = building.TryGetComp<CompRefuelable>();
                if (comp == null) continue;

                comp.TargetFuelLevel = targetLevel;
                changed++;
            }

            return changed > 0;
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
                             && d.comps != null && d.comps.Any(c => c.compClass == typeof(CompRefuelable)))
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => buildingDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            string buf = targetLevel.ToString("F0");
            listing.TextFieldNumericLabeled("Target fuel level: ", ref targetLevel, ref buf, 0f, 1000f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref buildingDefName, "buildingDefName", "");
            Scribe_Values.Look(ref targetLevel, "targetLevel", 100f);
        }
    }
}
