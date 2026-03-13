using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Adds flick designations to buildings of a specific type, toggling their power/state.
    /// Works with switches, power conduits, turrets, etc.
    /// </summary>
    public class Action_Flick : AutomationAction
    {
        public string buildingDefName = "";
        public bool flickOn = true; // desired state: true = want ON, false = want OFF

        public override string Label => "Flick building";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (buildingDefName.NullOrEmpty() ? "?" : buildingDefName);
                return $"Flick {name} → {(flickOn ? "ON" : "OFF")}";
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

            int flicked = 0;
            foreach (Thing building in buildings)
            {
                CompFlickable comp = building.TryGetComp<CompFlickable>();
                if (comp == null) continue;

                // Check if it needs flicking (current state != desired state)
                bool currentlyOn = comp.SwitchIsOn;
                if (currentlyOn == flickOn) continue;

                // Set the desired state and add flick designation
                comp.SwitchIsOn = flickOn;

                // Add flick designation if not already present
                if (map.designationManager.DesignationOn(building, DesignationDefOf.Flick) == null)
                {
                    map.designationManager.AddDesignation(
                        new Designation(building, DesignationDefOf.Flick));
                }
                flicked++;
            }

            return flicked > 0;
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
                             && d.comps != null && d.comps.Any(c => c.compClass == typeof(CompFlickable)))
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => buildingDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Rect row = listing.GetRect(24f);
            float w = row.width / 2f;
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x, row.y, w, 24f), "Flick ON",
                flickOn, () => flickOn = true);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Flick OFF",
                !flickOn, () => flickOn = false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref buildingDefName, "buildingDefName", "");
            Scribe_Values.Look(ref flickOn, "flickOn", true);
        }
    }
}
