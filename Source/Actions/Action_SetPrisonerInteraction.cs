using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Sets the prisoner interaction mode for all prisoners.
    /// Covers: AttemptRecruit, ReduceResistance, Release, Execution, Convert, Enslave, etc.
    /// Much more flexible than the individual RecruitPrisoner/ReleasePrisoner actions.
    /// </summary>
    public class Action_SetPrisonerInteraction : AutomationAction
    {
        public string interactionDefName = "";

        public override string Label => "Set prisoner interaction";

        public override string Description
        {
            get
            {
                PrisonerInteractionModeDef d = DefDatabase<PrisonerInteractionModeDef>
                    .GetNamedSilentFail(interactionDefName);
                string mode = d != null ? d.label.CapitalizeFirst() : (interactionDefName.NullOrEmpty() ? "?" : interactionDefName);
                return $"Set prisoner interaction → {mode}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool Execute(Map map)
        {
            PrisonerInteractionModeDef mode = DefDatabase<PrisonerInteractionModeDef>
                .GetNamedSilentFail(interactionDefName);
            if (mode == null) return false;

            var prisoners = map.mapPawns.PrisonersOfColonySpawned
                .Where(p => !p.Dead && p.guest != null)
                .ToList();

            if (prisoners.Count == 0) return false;

            foreach (Pawn prisoner in prisoners)
                prisoner.guest.SetExclusiveInteraction(mode);

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Interaction mode:");
            PrisonerInteractionModeDef cur = DefDatabase<PrisonerInteractionModeDef>
                .GetNamedSilentFail(interactionDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (interactionDefName.NullOrEmpty() ? "(select)" : interactionDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (var d in DefDatabase<PrisonerInteractionModeDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => interactionDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref interactionDefName, "interactionDefName", "");
        }
    }
}
