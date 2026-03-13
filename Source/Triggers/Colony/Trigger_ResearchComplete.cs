using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers when a specific research project is completed.
    /// Useful for: auto-enabling work types, switching research, building new things
    /// after a technology unlocks.
    /// </summary>
    public class Trigger_ResearchComplete : AutomationTrigger
    {
        public string researchDefName = "";

        public override string Label => "Research completed";

        public override string Description
        {
            get
            {
                ResearchProjectDef r = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(researchDefName);
                string name = r != null ? r.label.CapitalizeFirst() : (researchDefName.NullOrEmpty() ? "?" : researchDefName);
                return $"Research '{name}' is complete";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool IsTriggered(Map map)
        {
            ResearchProjectDef research = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(researchDefName);
            if (research == null) return false;

            return research.IsFinished;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Research project:");
            ResearchProjectDef cur = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(researchDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (researchDefName.NullOrEmpty() ? "(select)" : researchDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (ResearchProjectDef d in DefDatabase<ResearchProjectDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => researchDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref researchDefName, "researchDefName", "");
        }
    }
}
