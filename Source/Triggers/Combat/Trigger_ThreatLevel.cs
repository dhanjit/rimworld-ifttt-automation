using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers based on current threat level (total combat power of hostile pawns on map).
    /// More nuanced than EnemyCount — accounts for enemy strength, not just headcount.
    /// </summary>
    public class Trigger_ThreatLevel : AutomationTrigger
    {
        public CountComparator comparator = CountComparator.AtLeast;
        public float threshold = 100f;

        public override string Label => "Threat level";

        public override string Description
        {
            get
            {
                string comp = comparator == CountComparator.AtLeast ? "≥"
                    : comparator == CountComparator.AtMost ? "≤" : "=";
                return $"Threat level {comp} {threshold:F0} points";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 70f;

        public override bool IsTriggered(Map map)
        {
            float threatPoints = 0f;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.Dead || !pawn.Spawned) continue;
                if (pawn.Faction == null || !pawn.Faction.HostileTo(Faction.OfPlayer)) continue;

                // Combat power: base from kindDef + weapon contribution
                threatPoints += pawn.kindDef?.combatPower ?? 50f;
            }

            switch (comparator)
            {
                case CountComparator.AtLeast: return threatPoints >= threshold;
                case CountComparator.AtMost:  return threatPoints <= threshold;
                case CountComparator.Exactly: return Mathf.Abs(threatPoints - threshold) < 10f;
                default: return false;
            }
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            Rect row = listing.GetRect(24f);
            float w = row.width / 3f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "≥ At least",
                comparator == CountComparator.AtLeast, () => comparator = CountComparator.AtLeast);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "≤ At most",
                comparator == CountComparator.AtMost, () => comparator = CountComparator.AtMost);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "= Exactly",
                comparator == CountComparator.Exactly, () => comparator = CountComparator.Exactly);

            string buf = threshold.ToString("F0");
            listing.TextFieldNumericLabeled("Threat points: ", ref threshold, ref buf, 0f, 100000f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref comparator, "comparator", CountComparator.AtLeast);
            Scribe_Values.Look(ref threshold, "threshold", 100f);
        }
    }
}
