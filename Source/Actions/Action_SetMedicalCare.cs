using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Sets the medical care category for filtered pawns.
    /// </summary>
    public class Action_SetMedicalCare : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public MedicalCareCategory careLevel = MedicalCareCategory.Best;

        public override string Label => "Set medical care";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                return $"Set {kind} medical care → {CareLabel(careLevel)}";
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
                pawn.playerSettings.medCare = careLevel;

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Medical care level:");
            Rect row = listing.GetRect(24f);
            var levels = new[] {
                MedicalCareCategory.NoCare,
                MedicalCareCategory.NoMeds,
                MedicalCareCategory.HerbalOrWorse,
                MedicalCareCategory.NormalOrWorse,
                MedicalCareCategory.Best
            };
            float w = row.width / levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                var lvl = levels[i];
                PawnFilterHelper.DrawToggleBtn(
                    new Rect(row.x + w * i, row.y, w, 24f),
                    CareLabel(lvl),
                    careLevel == lvl,
                    () => careLevel = lvl);
            }
        }

        private static string CareLabel(MedicalCareCategory c)
        {
            switch (c)
            {
                case MedicalCareCategory.NoCare: return "No care";
                case MedicalCareCategory.NoMeds: return "No meds";
                case MedicalCareCategory.HerbalOrWorse: return "Herbal";
                case MedicalCareCategory.NormalOrWorse: return "Normal";
                case MedicalCareCategory.Best: return "Best";
                default: return c.ToString();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref careLevel, "careLevel", MedicalCareCategory.Best);
        }
    }
}
