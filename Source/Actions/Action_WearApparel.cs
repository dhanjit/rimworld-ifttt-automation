using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders filtered pawns to wear a specific apparel type from the map.
    /// Dispatches walk-to-and-wear jobs; prevents double-claiming items.
    /// </summary>
    public class Action_WearApparel : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string apparelDefName = "";

        public override string Label => "Wear apparel";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (apparelDefName.NullOrEmpty() ? "?" : apparelDefName);
                return $"Equip {pawnKind.ToString().ToLower()} with {name}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            ThingDef apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);
            if (apparelDef == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && !p.Downed && !p.InMentalState
                         && p.apparel != null)
                .ToList();

            if (pawns.Count == 0) return false;

            var items = map.listerThings.ThingsOfDef(apparelDef)
                .Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer) && t is Apparel)
                .ToList();

            var usedItems = new HashSet<Thing>();
            int wore = 0;

            foreach (Pawn pawn in pawns)
            {
                if (pawn.CurJobDef == JobDefOf.Wear) continue;

                // Skip if already wearing this type
                if (pawn.apparel.WornApparel.Any(a => a.def == apparelDef)) continue;

                Thing item = items.FirstOrDefault(t => !usedItems.Contains(t)
                    && pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Deadly));
                if (item == null) continue;

                Job job = JobMaker.MakeJob(JobDefOf.Wear, item);
                pawn.jobs.TryTakeOrderedJob(job);
                usedItems.Add(item);
                wore++;
            }

            return wore > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Apparel type:");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(apparelDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (apparelDefName.NullOrEmpty() ? "(select)" : apparelDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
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
