using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Assigns an apparel policy (outfit) to filtered pawns.
    /// </summary>
    public class Action_SetOutfit : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string outfitLabel = "";

        public override string Label => "Set outfit policy";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                string outfit = outfitLabel.NullOrEmpty() ? "?" : outfitLabel;
                return $"Set {kind} outfit → '{outfit}'";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            if (outfitLabel.NullOrEmpty()) return false;

            ApparelPolicy policy = Current.Game.outfitDatabase.AllOutfits
                .FirstOrDefault(o => o.label == outfitLabel);
            if (policy == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.outfits != null)
                .ToList();

            if (pawns.Count == 0) return false;

            foreach (Pawn pawn in pawns)
                pawn.outfits.CurrentApparelPolicy = policy;

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Outfit policy:");
            string btn = outfitLabel.NullOrEmpty() ? "(select)" : outfitLabel;
            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                if (Current.Game?.outfitDatabase != null)
                {
                    foreach (var o in Current.Game.outfitDatabase.AllOutfits)
                    {
                        string lbl = o.label;
                        opts.Add(new FloatMenuOption(lbl, () => outfitLabel = lbl));
                    }
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref outfitLabel, "outfitLabel", "");
        }
    }
}
