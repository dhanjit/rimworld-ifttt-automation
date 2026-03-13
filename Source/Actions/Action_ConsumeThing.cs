using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders filtered pawns to consume/ingest a specific item (food, drug, medicine).
    /// Dispatches walk-to-and-ingest jobs. Useful for: forced drug administration,
    /// emergency meal consumption, automatic penoxycyline dosing.
    /// </summary>
    public class Action_ConsumeThing : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string thingDefName = "";

        public override string Label => "Consume/ingest item";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (thingDefName.NullOrEmpty() ? "?" : thingDefName);
                return $"Have {pawnKind.ToString().ToLower()} consume {name}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            ThingDef thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
            if (thingDef == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && !p.Downed && !p.InMentalState)
                .ToList();

            if (pawns.Count == 0) return false;

            var items = map.listerThings.ThingsOfDef(thingDef)
                .Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer))
                .ToList();

            var usedItems = new HashSet<Thing>();
            int consumed = 0;

            foreach (Pawn pawn in pawns)
            {
                // Skip if already ingesting
                if (pawn.CurJobDef == JobDefOf.Ingest) continue;

                Thing item = items.FirstOrDefault(t => !usedItems.Contains(t)
                    && pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Deadly));
                if (item == null) continue;

                Job job = JobMaker.MakeJob(JobDefOf.Ingest, item);
                job.count = 1;
                pawn.jobs.TryTakeOrderedJob(job);
                usedItems.Add(item);
                consumed++;
            }

            return consumed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Item to consume:");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (thingDefName.NullOrEmpty() ? "(select)" : thingDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.ingestible != null && !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => thingDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref thingDefName, "thingDefName", "");
        }
    }
}
