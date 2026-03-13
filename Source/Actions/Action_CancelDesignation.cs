using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Cancels all designations of a specific type on the map.
    /// Useful for: cancel mining orders before raid, cancel hunting during winter, etc.
    /// </summary>
    public class Action_CancelDesignation : AutomationAction
    {
        public string designationDefName = "";

        public override string Label => "Cancel designations";

        public override string Description
        {
            get
            {
                DesignationDef d = DefDatabase<DesignationDef>.GetNamedSilentFail(designationDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (designationDefName.NullOrEmpty() ? "all" : designationDefName);
                return $"Cancel {name} designations";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool Execute(Map map)
        {
            DesignationDef desDef = null;
            if (!designationDefName.NullOrEmpty())
            {
                desDef = DefDatabase<DesignationDef>.GetNamedSilentFail(designationDefName);
                if (desDef == null) return false;
            }

            var designations = map.designationManager.AllDesignations
                .Where(d => desDef == null || d.def == desDef)
                .ToList();

            if (designations.Count == 0) return false;

            foreach (Designation des in designations)
                map.designationManager.RemoveDesignation(des);

            Messages.Message(
                $"[IFTTT] Cancelled {designations.Count} designation(s).",
                MessageTypeDefOf.NeutralEvent, historical: false);

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Designation type (empty = all):");
            DesignationDef cur = DefDatabase<DesignationDef>.GetNamedSilentFail(designationDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (designationDefName.NullOrEmpty() ? "(all designations)" : designationDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("(all designations)", () => designationDefName = ""));
                foreach (DesignationDef d in DefDatabase<DesignationDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => designationDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref designationDefName, "designationDefName", "");
        }
    }
}
