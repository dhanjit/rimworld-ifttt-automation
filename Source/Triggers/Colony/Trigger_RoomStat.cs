using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers based on room stats (impressiveness, cleanliness, wealth, beauty, space).
    /// Checks all rooms on the map and triggers if ANY room matches the condition.
    /// </summary>
    public class Trigger_RoomStat : AutomationTrigger
    {
        public string roomStatDefName = "Impressiveness";
        public CountComparator comparator = CountComparator.AtMost;
        public float threshold = 50f;

        public override string Label => "Room stat";

        public override string Description
        {
            get
            {
                RoomStatDef stat = DefDatabase<RoomStatDef>.GetNamedSilentFail(roomStatDefName);
                string name = stat != null ? stat.label.CapitalizeFirst() : roomStatDefName;
                string comp = comparator == CountComparator.AtLeast ? "≥"
                    : comparator == CountComparator.AtMost ? "≤" : "=";
                return $"Any room {name} {comp} {threshold:F1}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool IsTriggered(Map map)
        {
            RoomStatDef stat = DefDatabase<RoomStatDef>.GetNamedSilentFail(roomStatDefName);
            if (stat == null) return false;

            var seenRooms = new HashSet<int>();
            foreach (Region region in map.regionGrid.AllRegions_NoRebuild_InvalidAllowed)
            {
                Room room = region.Room;
                if (room == null || !seenRooms.Add(room.ID)) continue;
                if (room.TouchesMapEdge) continue; // outdoors
                if (room.IsDoorway) continue;

                float val = room.GetStat(stat);
                bool matches = false;
                switch (comparator)
                {
                    case CountComparator.AtLeast: matches = val >= threshold; break;
                    case CountComparator.AtMost:  matches = val <= threshold; break;
                    case CountComparator.Exactly: matches = Mathf.Abs(val - threshold) < 0.5f; break;
                }

                if (matches) return true;
            }

            return false;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Room stat:");
            RoomStatDef cur = DefDatabase<RoomStatDef>.GetNamedSilentFail(roomStatDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (roomStatDefName.NullOrEmpty() ? "(select)" : roomStatDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (RoomStatDef d in DefDatabase<RoomStatDef>.AllDefsListForReading
                    .Where(d => !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => roomStatDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            // Comparator
            Rect row = listing.GetRect(24f);
            float w = row.width / 3f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "≥ At least",
                comparator == CountComparator.AtLeast, () => comparator = CountComparator.AtLeast);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "≤ At most",
                comparator == CountComparator.AtMost, () => comparator = CountComparator.AtMost);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "= Exactly",
                comparator == CountComparator.Exactly, () => comparator = CountComparator.Exactly);

            string buf = threshold.ToString("F1");
            listing.TextFieldNumericLabeled("Threshold: ", ref threshold, ref buf, -1000f, 10000f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref roomStatDefName, "roomStatDefName", "Impressiveness");
            Scribe_Values.Look(ref comparator, "comparator", CountComparator.AtMost);
            Scribe_Values.Look(ref threshold, "threshold", 50f);
        }
    }
}
