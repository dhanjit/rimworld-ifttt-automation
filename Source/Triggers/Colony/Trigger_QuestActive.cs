using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Triggers when any quest (or a specific quest type) is active.
    /// Can check for: any active quest, quests with specific tags, timed quests nearing deadline.
    /// </summary>
    public class Trigger_QuestActive : AutomationTrigger
    {
        public enum QuestQuery { AnyActive, AnyThreatening, AnyExpiringSoon, NoActiveQuests }

        public QuestQuery query = QuestQuery.AnyActive;
        public int expiryHours = 24; // for AnyExpiringSoon

        public override string Label => "Quest active";

        public override string Description
        {
            get
            {
                switch (query)
                {
                    case QuestQuery.AnyActive: return "Any quest is active";
                    case QuestQuery.AnyThreatening: return "A threatening quest is active";
                    case QuestQuery.AnyExpiringSoon: return $"A quest expires within {expiryHours}h";
                    case QuestQuery.NoActiveQuests: return "No quests are active";
                    default: return "Quest check";
                }
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight
        {
            get
            {
                float h = 30f;
                if (query == QuestQuery.AnyExpiringSoon) h += 30f;
                return h;
            }
        }

        public override bool IsTriggered(Map map)
        {
            var quests = Find.QuestManager.QuestsListForReading
                .Where(q => q.State == QuestState.Ongoing)
                .ToList();

            switch (query)
            {
                case QuestQuery.AnyActive:
                    return quests.Any();

                case QuestQuery.AnyThreatening:
                    return quests.Any(q => q.InvolvedFactions
                        .Any(f => f.HostileTo(Faction.OfPlayer)));

                case QuestQuery.AnyExpiringSoon:
                    int tickThreshold = expiryHours * 2500; // 2500 ticks per hour
                    return quests.Any(q =>
                    {
                        foreach (QuestPart part in q.PartsListForReading)
                        {
                            if (part is QuestPart_Delay delay)
                            {
                                int ticksLeft = delay.TicksLeft;
                                if (ticksLeft > 0 && ticksLeft <= tickThreshold)
                                    return true;
                            }
                        }
                        return false;
                    });

                case QuestQuery.NoActiveQuests:
                    return !quests.Any();

                default: return false;
            }
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            Rect row = listing.GetRect(24f);
            float w = row.width / 4f;
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x, row.y, w, 24f), "Any active",
                query == QuestQuery.AnyActive, () => query = QuestQuery.AnyActive);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w, row.y, w, 24f), "Threatening",
                query == QuestQuery.AnyThreatening, () => query = QuestQuery.AnyThreatening);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 2, row.y, w, 24f), "Expiring",
                query == QuestQuery.AnyExpiringSoon, () => query = QuestQuery.AnyExpiringSoon);
            PawnFilterHelper.DrawToggleBtn(new Rect(row.x + w * 3, row.y, w, 24f), "None",
                query == QuestQuery.NoActiveQuests, () => query = QuestQuery.NoActiveQuests);

            if (query == QuestQuery.AnyExpiringSoon)
            {
                string buf = expiryHours.ToString();
                listing.TextFieldNumericLabeled("Expiry within (hours): ", ref expiryHours, ref buf, 1, 240);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref query, "query", QuestQuery.AnyActive);
            Scribe_Values.Look(ref expiryHours, "expiryHours", 24);
        }
    }
}
