using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Assigns a master colonist to colony animals.
    /// Auto-pairs animals with the best Animals skill colonist, or a specific colonist by name.
    /// </summary>
    public class Action_SetAnimalMaster : AutomationAction
    {
        public string raceDefName = "";
        public string masterName = ""; // empty = best handler
        public bool clearMaster = false;

        public override string Label => "Set animal master";

        public override string Description
        {
            get
            {
                string race = raceDefName.NullOrEmpty() ? "animals" : raceDefName;
                if (clearMaster) return $"Clear master for {race}";
                string master = masterName.NullOrEmpty() ? "best handler" : masterName;
                return $"Set {race} master → {master}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 130f;

        public override bool Execute(Map map)
        {
            var animals = PawnFilterHelper.GetPawns(map, PawnKindFilter.Animal, "", raceDefName)
                .Where(p => !p.Dead && p.Spawned && p.Faction == Faction.OfPlayer
                         && p.training != null && p.playerSettings != null)
                .ToList();

            if (animals.Count == 0) return false;

            Pawn master = null;
            if (!clearMaster)
            {
                if (!masterName.NullOrEmpty())
                {
                    master = map.mapPawns.FreeColonistsSpawned
                        .FirstOrDefault(p => p.LabelShort == masterName);
                }
                else
                {
                    master = map.mapPawns.FreeColonistsSpawned
                        .Where(p => !p.Downed && p.skills != null)
                        .OrderByDescending(p => p.skills.GetSkill(SkillDefOf.Animals).Level)
                        .FirstOrDefault();
                }

                if (master == null) return false;
            }

            int changed = 0;
            foreach (Pawn animal in animals)
            {
                Pawn currentMaster = animal.playerSettings.Master;
                if (currentMaster != master)
                {
                    animal.playerSettings.Master = master;
                    changed++;
                }
            }

            return changed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Animal race (empty = all):");
            PawnFilterHelper.DrawRaceDropdown(raceDefName, v => raceDefName = v, listing.GetRect(24f));

            listing.CheckboxLabeled("Clear master (no master)", ref clearMaster);

            if (!clearMaster)
            {
                listing.Label("Master name (empty = best handler):");
                masterName = listing.TextEntry(masterName);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref raceDefName, "raceDefName", "");
            Scribe_Values.Look(ref masterName, "masterName", "");
            Scribe_Values.Look(ref clearMaster, "clearMaster", false);
        }
    }
}
