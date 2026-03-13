using System.Linq;
using RimWorld;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Designates colony animals for release to the wild.
    /// Useful for managing overpopulation or releasing unwanted bonded animals.
    /// </summary>
    public class Action_ReleaseAnimalToWild : AutomationAction
    {
        public string raceDefName = "";
        public int releaseCount = 1;
        public bool excludeBonded = true;

        public override string Label => "Release animal to wild";

        public override string Description
        {
            get
            {
                string race = raceDefName.NullOrEmpty() ? "animal" : raceDefName;
                return $"Release {releaseCount} {race}(s) to the wild";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            var animals = PawnFilterHelper.GetPawns(map, PawnKindFilter.Animal, "", raceDefName)
                .Where(p => !p.Dead && p.Spawned && p.Faction == Faction.OfPlayer)
                .ToList();

            if (excludeBonded)
                animals = animals
                    .Where(p => p.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Bond) == null)
                    .ToList();

            // Prefer smaller/less valuable animals
            animals = animals.OrderBy(p => p.BodySize).Take(releaseCount).ToList();

            if (animals.Count == 0) return false;

            int released = 0;
            foreach (Pawn animal in animals)
            {
                if (map.designationManager.DesignationOn(animal, DesignationDefOf.ReleaseAnimalToWild) != null)
                    continue;

                map.designationManager.AddDesignation(
                    new Designation(animal, DesignationDefOf.ReleaseAnimalToWild));
                released++;
            }

            return released > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Animal race (empty = any):");
            PawnFilterHelper.DrawRaceDropdown(raceDefName, v => raceDefName = v, listing.GetRect(24f));

            string buf = releaseCount.ToString();
            listing.TextFieldNumericLabeled("Animals to release: ", ref releaseCount, ref buf, 1, 50);
            listing.CheckboxLabeled("Exclude bonded animals", ref excludeBonded);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref raceDefName, "raceDefName", "");
            Scribe_Values.Look(ref releaseCount, "releaseCount", 1);
            Scribe_Values.Look(ref excludeBonded, "excludeBonded", true);
        }
    }
}
