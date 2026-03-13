using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Drafts or undrafts filtered pawns. More targeted than DraftAllShooters —
    /// works with pawn kind/race filters and supports undrafting.
    /// </summary>
    public class Action_DraftPawn : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public bool draft = true; // true = draft, false = undraft

        public override string Label => "Draft/undraft pawns";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                return draft ? $"Draft all {kind}" : $"Undraft all {kind}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 80f;

        public override bool Execute(Map map)
        {
            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.drafter != null && !p.Downed && !p.InMentalState)
                .ToList();

            if (pawns.Count == 0) return false;

            int changed = 0;
            foreach (Pawn pawn in pawns)
            {
                if (pawn.drafter.Drafted != draft)
                {
                    pawn.drafter.Drafted = draft;
                    changed++;
                }
            }

            return changed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            Rect row = listing.GetRect(24f);
            float w = row.width / 2f;
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x, row.y, w, 24f), "Draft",
                draft, () => draft = true);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Undraft",
                !draft, () => draft = false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref draft, "draft", true);
        }
    }
}
