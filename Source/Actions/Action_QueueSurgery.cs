using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Queues a surgical operation on filtered pawns.
    /// Supports any RecipeDef marked as surgery (implants, bionics, amputations, etc.).
    /// </summary>
    public class Action_QueueSurgery : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string recipeDefName = "";
        public string bodyPartLabel = ""; // optional: specific body part

        public override string Label => "Queue surgery";

        public override string Description
        {
            get
            {
                RecipeDef r = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeDefName);
                string name = r != null ? r.label.CapitalizeFirst() : (recipeDefName.NullOrEmpty() ? "?" : recipeDefName);
                return $"Queue {name} on {pawnKind.ToString().ToLower()}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 130f;

        public override bool Execute(Map map)
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeDefName);
            if (recipe == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.BillStack != null)
                .ToList();

            if (pawns.Count == 0) return false;

            int queued = 0;
            foreach (Pawn pawn in pawns)
            {
                // Skip if surgery already queued
                if (pawn.BillStack.Bills.OfType<Bill_Medical>().Any(b => b.recipe == recipe))
                    continue;

                // Check if recipe is valid for this pawn
                if (!recipe.Worker.GetPartsToApplyOn(pawn, recipe).Any())
                    continue;

                BodyPartRecord part = null;
                if (!bodyPartLabel.NullOrEmpty())
                {
                    part = recipe.Worker.GetPartsToApplyOn(pawn, recipe)
                        .FirstOrDefault(bp => bp.Label == bodyPartLabel);
                    if (part == null) continue;
                }
                else
                {
                    // Auto-select first valid part
                    part = recipe.Worker.GetPartsToApplyOn(pawn, recipe).FirstOrDefault();
                }

                Bill_Medical bill = new Bill_Medical(recipe, null);
                bill.Part = part;
                pawn.BillStack.AddBill(bill);
                queued++;
            }

            return queued > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Surgery/Operation:");
            RecipeDef cur = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (recipeDefName.NullOrEmpty() ? "(select)" : recipeDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (RecipeDef r in DefDatabase<RecipeDef>.AllDefsListForReading
                    .Where(r => r.IsSurgery && !r.label.NullOrEmpty())
                    .OrderBy(r => r.label))
                {
                    string dn = r.defName;
                    opts.Add(new FloatMenuOption(r.label.CapitalizeFirst(), () =>
                    {
                        recipeDefName = dn;
                        bodyPartLabel = ""; // reset part when recipe changes
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            listing.Label("Body part (empty = auto):");
            string partBtn = bodyPartLabel.NullOrEmpty() ? "(auto-select)" : bodyPartLabel;
            if (Widgets.ButtonText(listing.GetRect(24f), partBtn))
            {
                var partOpts = new List<FloatMenuOption>();
                partOpts.Add(new FloatMenuOption("(auto-select first valid)", () => bodyPartLabel = ""));

                RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeDefName);
                if (recipe != null)
                {
                    // Show parts from a sample pawn
                    Map m = Find.CurrentMap ?? Find.AnyPlayerHomeMap;
                    Pawn sample = m?.mapPawns.FreeColonistsSpawned.FirstOrDefault();
                    if (sample != null)
                    {
                        foreach (BodyPartRecord bp in recipe.Worker.GetPartsToApplyOn(sample, recipe))
                        {
                            string lbl = bp.Label;
                            partOpts.Add(new FloatMenuOption(lbl, () => bodyPartLabel = lbl));
                        }
                    }
                }
                Find.WindowStack.Add(new FloatMenu(partOpts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref recipeDefName, "recipeDefName", "");
            Scribe_Values.Look(ref bodyPartLabel, "bodyPartLabel", "");
        }
    }
}
