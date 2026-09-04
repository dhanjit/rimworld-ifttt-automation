using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Toggles self-tend setting for colonists with medical skill.
    /// Useful for: enabling self-tend when doctor is downed, disabling when doctor recovers.
    /// </summary>
    public class Action_SelfTend : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public bool enable = true;
        public int minMedicalSkill = 0; // only enable for pawns with at least this medical skill

        public override string Label => "Toggle self-tend";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                string skill = enable && minMedicalSkill > 0 ? $" (min skill {minMedicalSkill})" : "";
                return enable ? $"Enable self-tend for {kind}{skill}" : $"Disable self-tend for {kind}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.playerSettings != null
                         && p.def.race.Humanlike)
                .ToList();

            if (pawns.Count == 0) return false;

            int changed = 0;
            foreach (Pawn pawn in pawns)
            {
                if (enable && minMedicalSkill > 0)
                {
                    int skill = pawn.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    if (skill < minMedicalSkill) continue;
                }

                if (pawn.playerSettings.selfTend != enable)
                {
                    pawn.playerSettings.selfTend = enable;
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
                new Rect(row.x, row.y, w, 24f), "Enable",
                enable, () => enable = true);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Disable",
                !enable, () => enable = false);

            if (enable)
            {
                string buf = minMedicalSkill.ToString();
                listing.TextFieldNumericLabeled("Min medical skill: ", ref minMedicalSkill, ref buf, 0, 20);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref enable, "enable", true);
            Scribe_Values.Look(ref minMedicalSkill, "minMedicalSkill", 0);
        }
    }
}
