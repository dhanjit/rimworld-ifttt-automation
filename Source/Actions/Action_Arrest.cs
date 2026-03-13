using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders a colonist to arrest a target pawn and take them to a prison bed.
    /// Targets: downed non-hostile pawns, visitors (will anger faction), etc.
    /// </summary>
    public class Action_Arrest : AutomationAction
    {
        public bool onlyDowned = true;
        public bool onlyGuests = false;

        public override string Label => "Arrest pawn";

        public override string Description
        {
            get
            {
                if (onlyDowned) return "Arrest downed non-colonist pawns";
                if (onlyGuests) return "Arrest visiting guests";
                return "Arrest eligible pawns";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool Execute(Map map)
        {
            // Find arrest targets
            var targets = map.mapPawns.AllPawnsSpawned
                .Where(p => !p.Dead && p.Spawned
                         && p.Faction != Faction.OfPlayer
                         && !p.IsPrisonerOfColony
                         && !p.RaceProps.Animal
                         && p.def.race.Humanlike)
                .Where(p =>
                {
                    if (onlyDowned && !p.Downed) return false;
                    if (onlyGuests && p.HostFaction != Faction.OfPlayer) return false;
                    return true;
                })
                .ToList();

            if (targets.Count == 0) return false;

            // Find available bed
            var bed = map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>()
                .FirstOrDefault(b => b.ForPrisoners && !b.AnyOccupants);
            if (bed == null) return false;

            var colonists = map.mapPawns.FreeColonistsSpawned
                .Where(p => !p.Downed && !p.InMentalState)
                .ToList();

            int arrested = 0;
            foreach (Pawn target in targets)
            {
                Pawn warden = colonists
                    .Where(c => c.CanReserveAndReach(target, PathEndMode.ClosestTouch, Danger.Deadly))
                    .OrderBy(c => c.Position.DistanceTo(target.Position))
                    .FirstOrDefault();

                if (warden == null) continue;

                Job job = JobMaker.MakeJob(JobDefOf.Arrest, target, bed);
                job.count = 1;
                warden.jobs.TryTakeOrderedJob(job);
                arrested++;
                break; // one arrest per fire
            }

            return arrested > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.CheckboxLabeled("Only downed pawns", ref onlyDowned);
            listing.CheckboxLabeled("Only visiting guests", ref onlyGuests);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref onlyDowned, "onlyDowned", true);
            Scribe_Values.Look(ref onlyGuests, "onlyGuests", false);
        }
    }
}
