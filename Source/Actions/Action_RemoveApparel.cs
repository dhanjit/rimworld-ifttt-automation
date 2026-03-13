using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders filtered pawns to remove a specific worn apparel type.
    /// The apparel is dropped on the ground (can be combined with haul action).
    /// </summary>
    public class Action_RemoveApparel : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string apparelDefName = "";

        public override string Label => "Remove apparel";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (apparelDefName.NullOrEmpty() ? "any" : apparelDefName);
                return $"Remove {name} from {pawnKind.ToString().ToLower()}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            ThingDef apparelDef = apparelDefName.NullOrEmpty()
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && !p.Downed && p.apparel != null)
                .ToList();

            if (pawns.Count == 0) return false;

            int removed = 0;
            foreach (Pawn pawn in pawns)
            {
                var worn = pawn.apparel.WornApparel
                    .Where(a => apparelDef == null || a.def == apparelDef)
                    .ToList();

                foreach (Apparel ap in worn)
                {
                    Job job = JobMaker.MakeJob(JobDefOf.RemoveApparel, ap);
                    job.haulDroppedApparel = true;
                    pawn.jobs.TryTakeOrderedJob(job);
                    removed++;
                    break; // one removal job per pawn per fire
                }
            }

            return removed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Apparel to remove (empty = any):");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (apparelDefName.NullOrEmpty() ? "(any worn apparel)" : apparelDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("(any worn apparel)", () => apparelDefName = ""));
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.IsApparel && !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => apparelDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref apparelDefName, "apparelDefName", "");
        }
    }
}
