using System.Linq;
using RimWorld;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Banishes a colonist from the colony. Use with extreme caution.
    /// Targets the colonist with lowest mood/skill to minimize impact.
    /// </summary>
    public class Action_BanishPawn : AutomationAction
    {
        public bool lowestMood = true;
        public string specificPawnName = "";

        public override string Label => "Banish pawn";

        public override string Description =>
            specificPawnName.NullOrEmpty()
                ? "Banish the lowest-mood colonist"
                : $"Banish {specificPawnName}";

        public override bool HasConfig => true;
        public override float ConfigHeight => 60f;

        public override bool Execute(Map map)
        {
            Pawn target;
            if (!specificPawnName.NullOrEmpty())
            {
                target = map.mapPawns.FreeColonistsSpawned
                    .FirstOrDefault(p => p.LabelShort == specificPawnName);
            }
            else if (lowestMood)
            {
                target = map.mapPawns.FreeColonistsSpawned
                    .Where(p => !p.Downed)
                    .OrderBy(p => p.needs?.mood?.CurLevelPercentage ?? 1f)
                    .FirstOrDefault();
            }
            else
            {
                return false;
            }

            if (target == null) return false;

            // Only banish if more than 1 colonist to prevent wiping the colony
            if (map.mapPawns.FreeColonistsSpawnedCount <= 1) return false;

            PawnBanishUtility.Banish(target);

            Messages.Message(
                $"[IFTTT] {target.LabelShort} has been banished from the colony.",
                MessageTypeDefOf.NegativeEvent, historical: false);

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.CheckboxLabeled("Target lowest-mood colonist", ref lowestMood);

            listing.Label("Or specific pawn name (leave empty for auto):");
            specificPawnName = listing.TextEntry(specificPawnName);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lowestMood, "lowestMood", true);
            Scribe_Values.Look(ref specificPawnName, "specificPawnName", "");
        }
    }
}
