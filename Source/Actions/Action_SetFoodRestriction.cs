using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Assigns a food restriction/policy to filtered pawns.
    /// </summary>
    public class Action_SetFoodRestriction : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string foodPolicyLabel = "";

        public override string Label => "Set food restriction";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                string pol = foodPolicyLabel.NullOrEmpty() ? "?" : foodPolicyLabel;
                return $"Set {kind} food restriction → '{pol}'";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            if (foodPolicyLabel.NullOrEmpty()) return false;

            FoodPolicy policy = Current.Game.foodRestrictionDatabase.AllFoodRestrictions
                .FirstOrDefault(f => f.label == foodPolicyLabel);
            if (policy == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.foodRestriction != null)
                .ToList();

            if (pawns.Count == 0) return false;

            foreach (Pawn pawn in pawns)
                pawn.foodRestriction.CurrentFoodPolicy = policy;

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Food restriction:");
            string btn = foodPolicyLabel.NullOrEmpty() ? "(select)" : foodPolicyLabel;
            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                if (Current.Game?.foodRestrictionDatabase != null)
                {
                    foreach (var f in Current.Game.foodRestrictionDatabase.AllFoodRestrictions)
                    {
                        string lbl = f.label;
                        opts.Add(new FloatMenuOption(lbl, () => foodPolicyLabel = lbl));
                    }
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref foodPolicyLabel, "foodPolicyLabel", "");
        }
    }
}
