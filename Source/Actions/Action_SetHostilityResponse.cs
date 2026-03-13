using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Sets the hostility response mode for filtered pawns.
    /// Modes: Ignore (stand ground), Flee (run away), Attack (fight back).
    /// </summary>
    public class Action_SetHostilityResponse : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public HostilityResponseMode responseMode = HostilityResponseMode.Flee;

        public override string Label => "Set hostility response";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                return $"Set {kind} hostility response → {responseMode}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.playerSettings != null)
                .ToList();

            if (pawns.Count == 0) return false;

            foreach (Pawn pawn in pawns)
                pawn.playerSettings.hostilityResponse = responseMode;

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Hostility response:");
            Rect row = listing.GetRect(24f);
            float w = row.width / 3f;

            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x, row.y, w, 24f), "Ignore",
                responseMode == HostilityResponseMode.Ignore,
                () => responseMode = HostilityResponseMode.Ignore);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Flee",
                responseMode == HostilityResponseMode.Flee,
                () => responseMode = HostilityResponseMode.Flee);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w * 2, row.y, w, 24f), "Attack",
                responseMode == HostilityResponseMode.Attack,
                () => responseMode = HostilityResponseMode.Attack);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref responseMode, "responseMode", HostilityResponseMode.Flee);
        }
    }
}
