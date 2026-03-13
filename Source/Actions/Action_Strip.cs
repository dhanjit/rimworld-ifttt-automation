using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders colonists to strip filtered pawns (prisoners, downed enemies, corpses).
    /// Useful for: auto-strip dead raiders, strip prisoners for re-equipping.
    /// </summary>
    public class Action_Strip : AutomationAction
    {
        public PawnKindFilter targetKind = PawnKindFilter.Prisoner;
        public bool includeDead = true;

        public override string Label => "Strip pawn";

        public override string Description
        {
            get
            {
                string kind = targetKind.ToString().ToLower();
                return includeDead ? $"Strip {kind} (living & dead)" : $"Strip living {kind}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 80f;

        public override bool Execute(Map map)
        {
            // Find strippable targets
            var targets = map.mapPawns.AllPawnsSpawned
                .Where(p => MatchesFilter(p) && StrippableUtility.CanBeStrippedByColony(p))
                .ToList();

            if (targets.Count == 0) return false;

            var colonists = map.mapPawns.FreeColonistsSpawned
                .Where(p => !p.Downed && !p.InMentalState && p.workSettings != null)
                .ToList();

            if (colonists.Count == 0) return false;

            int stripped = 0;
            foreach (Pawn target in targets)
            {
                // Find nearest available colonist
                Pawn worker = colonists
                    .Where(c => c.CanReserveAndReach(target, PathEndMode.ClosestTouch, Danger.Deadly))
                    .OrderBy(c => c.Position.DistanceTo(target.Position))
                    .FirstOrDefault();

                if (worker == null) continue;

                Job job = JobMaker.MakeJob(JobDefOf.Strip, target);
                worker.jobs.TryTakeOrderedJob(job);
                stripped++;
            }

            return stripped > 0;
        }

        private bool MatchesFilter(Pawn p)
        {
            if (!p.Spawned) return false;
            if (p.Dead && !includeDead) return false;

            switch (targetKind)
            {
                case PawnKindFilter.Prisoner:
                    return p.IsPrisonerOfColony || (p.Dead && p.guest?.IsPrisoner == true);
                case PawnKindFilter.Colonist:
                    return false; // shouldn't strip own colonists normally
                case PawnKindFilter.Animal:
                    return p.RaceProps.Animal;
                case PawnKindFilter.Any:
                    return p.Faction != Faction.OfPlayer || p.Dead;
                default:
                    return false;
            }
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(targetKind, v => targetKind = v, listing);
            listing.CheckboxLabeled("Include dead (strip corpses)", ref includeDead);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref targetKind, "targetKind", PawnKindFilter.Prisoner);
            Scribe_Values.Look(ref includeDead, "includeDead", true);
        }
    }
}
