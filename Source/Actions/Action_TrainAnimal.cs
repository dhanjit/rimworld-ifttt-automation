using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Enables or disables training for a specific skill on colony animals.
    /// Supports: Tameness, Obedience, Release, Rescue, Haul.
    /// </summary>
    public class Action_TrainAnimal : AutomationAction
    {
        public string raceDefName = "";
        public string trainableDefName = "";
        public bool enable = true;

        public override string Label => "Train animal";

        public override string Description
        {
            get
            {
                TrainableDef td = DefDatabase<TrainableDef>.GetNamedSilentFail(trainableDefName);
                string skill = td != null ? td.label.CapitalizeFirst() : (trainableDefName.NullOrEmpty() ? "?" : trainableDefName);
                string race = raceDefName.NullOrEmpty() ? "animals" : raceDefName;
                return enable ? $"Enable {skill} training on {race}" : $"Disable {skill} training on {race}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 130f;

        public override bool Execute(Map map)
        {
            TrainableDef trainable = DefDatabase<TrainableDef>.GetNamedSilentFail(trainableDefName);
            if (trainable == null) return false;

            var animals = PawnFilterHelper.GetPawns(map, PawnKindFilter.Animal, "", raceDefName)
                .Where(p => !p.Dead && p.Spawned && p.training != null
                         && p.Faction == Faction.OfPlayer)
                .ToList();

            if (animals.Count == 0) return false;

            int changed = 0;
            foreach (Pawn animal in animals)
            {
                if (animal.training.CanAssignToTrain(trainable).Accepted)
                {
                    bool current = animal.training.GetWanted(trainable);
                    if (current != enable)
                    {
                        animal.training.SetWantedRecursive(trainable, enable);
                        changed++;
                    }
                }
            }

            return changed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Animal race (empty = all):");
            PawnFilterHelper.DrawRaceDropdown(raceDefName, v => raceDefName = v, listing.GetRect(24f));

            listing.Label("Training skill:");
            TrainableDef cur = DefDatabase<TrainableDef>.GetNamedSilentFail(trainableDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (trainableDefName.NullOrEmpty() ? "(select)" : trainableDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (TrainableDef d in DefDatabase<TrainableDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => trainableDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Rect row = listing.GetRect(24f);
            float w = row.width / 2f;
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x, row.y, w, 24f), "Enable",
                enable, () => enable = true);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Disable",
                !enable, () => enable = false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref raceDefName, "raceDefName", "");
            Scribe_Values.Look(ref trainableDefName, "trainableDefName", "");
            Scribe_Values.Look(ref enable, "enable", true);
        }
    }
}
