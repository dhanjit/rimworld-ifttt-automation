using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Starts a social gathering (party, ceremony, etc.) at the best available gathering spot.
    /// Useful for mood management automation.
    /// </summary>
    public class Action_StartGathering : AutomationAction
    {
        public string gatheringDefName = "";

        public override string Label => "Start gathering";

        public override string Description
        {
            get
            {
                GatheringDef d = DefDatabase<GatheringDef>.GetNamedSilentFail(gatheringDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (gatheringDefName.NullOrEmpty() ? "party" : gatheringDefName);
                return $"Start {name}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool Execute(Map map)
        {
            GatheringDef gathering = null;
            if (!gatheringDefName.NullOrEmpty())
                gathering = DefDatabase<GatheringDef>.GetNamedSilentFail(gatheringDefName);

            // Default to party if no specific gathering selected
            if (gathering == null)
                gathering = DefDatabase<GatheringDef>.GetNamedSilentFail("Party");

            if (gathering == null) return false;

            // Check if a gathering is already happening
            if (map.lordManager.lords.Any(l => l.LordJob is LordJob_Joinable_Party))
                return false;

            // Try to start the gathering
            Pawn organizer = map.mapPawns.FreeColonistsSpawned
                .Where(p => !p.Downed && !p.InMentalState && p.health.capacities.CapableOf(PawnCapacityDefOf.Talking))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0)
                .FirstOrDefault();

            if (organizer == null) return false;

            if (gathering.Worker.TryExecute(map, organizer))
            {
                Messages.Message(
                    $"[IFTTT] {organizer.LabelShort} is organizing a {gathering.label}.",
                    MessageTypeDefOf.PositiveEvent, historical: false);
                return true;
            }

            return false;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Gathering type:");
            GatheringDef cur = DefDatabase<GatheringDef>.GetNamedSilentFail(gatheringDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (gatheringDefName.NullOrEmpty() ? "(select)" : gatheringDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (GatheringDef d in DefDatabase<GatheringDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => gatheringDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref gatheringDefName, "gatheringDefName", "");
        }
    }
}
