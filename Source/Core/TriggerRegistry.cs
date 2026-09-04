using System;
using System.Collections.Generic;
using RimWorldIFTTT.Triggers;

namespace RimWorldIFTTT
{
    /// <summary>
    /// Central registry of all available trigger types.
    /// Organized by category for readability; the UI uses the flat AllTypes list.
    /// </summary>
    public static class TriggerRegistry
    {
        public static readonly List<Type> AllTypes = new List<Type>
        {
            // ── Original triggers ─────────────────────────────────────────────
            typeof(Trigger_HasSkillTrainer),
            typeof(Trigger_UnderAttack),
            typeof(Trigger_CanContactFaction),
            typeof(Trigger_SurplusSilver),
            typeof(Trigger_VisitorPresent),

            // ── Combat ────────────────────────────────────────────────────────
            typeof(Trigger_ColonistDowned),
            typeof(Trigger_FireOnMap),
            typeof(Trigger_EnemyCount),
            typeof(Trigger_MechanoidPresent),
            typeof(Trigger_RaidIncoming),

            // ── Colony management ─────────────────────────────────────────────
            typeof(Trigger_FoodLow),
            typeof(Trigger_ItemCount),
            typeof(Trigger_PawnMoodLow),
            typeof(Trigger_ColonistIdle),
            typeof(Trigger_PowerFailure),
            typeof(Trigger_SeasonIs),
            typeof(Trigger_TimeOfDay),
            typeof(Trigger_WeatherIs),
            typeof(Trigger_AnimalTamable),
            typeof(Trigger_AnimalOverpopulated),
            typeof(Trigger_AnimalGearWornOut),
            typeof(Trigger_ColonistCount),
            typeof(Trigger_ResearchQueueEmpty),
            typeof(Trigger_BedCapacity),
            typeof(Trigger_MentalBreak),
            typeof(Trigger_SkillTrainerAvailable),

            // ── Economy ───────────────────────────────────────────────────────
            typeof(Trigger_WealthAbove),
            typeof(Trigger_StockpileItem),
            typeof(Trigger_TraderArrived),
            typeof(Trigger_DrillResourceAbove),

            // ── Social ────────────────────────────────────────────────────────
            typeof(Trigger_FactionGoodwillBelow),
            typeof(Trigger_PrisonerPresent),
            typeof(Trigger_OrbitalTraderPresent),
            typeof(Trigger_NeutralFactionNearby),

            // ── Medical ───────────────────────────────────────────────────────
            typeof(Trigger_PawnHasInjury),
            typeof(Trigger_PawnHasDisease),
            typeof(Trigger_PawnBloodLoss),
            typeof(Trigger_PawnToxicityHigh),

            // ── Animal enhancement ────────────────────────────────────────────
            typeof(Trigger_AnimalMissingHediff),

            // ── Colony management (extended) ────────────────────────────────────
            typeof(Trigger_Interval),          // pure timer — always true, use with rule frequency
            typeof(Trigger_ElectricityLevel),  // total battery charge on map
            typeof(Trigger_CropState),         // growing zone crop readiness/blight/rest
            typeof(Trigger_RoomStat),          // room impressiveness/cleanliness/beauty/etc.
            typeof(Trigger_ResearchComplete),  // specific research project is done
            typeof(Trigger_ColonyMood),        // average colony mood threshold
            typeof(Trigger_QuestActive),       // active quest state check

            // ── Combat (extended) ───────────────────────────────────────────────
            typeof(Trigger_ThreatLevel),       // total hostile combat power on map

            // ── Generic (mod-agnostic, configurable) ──────────────────────────
            typeof(Trigger_ThingCount),
            typeof(Trigger_PawnState),
            typeof(Trigger_PawnProperty),  // runtime-reflective scalar property trigger
            typeof(Trigger_MapState),
            typeof(Trigger_Variable),      // state machine: read a named numeric variable
            typeof(Trigger_ShuttleState),  // transport shuttle state (docked/loading/ready/gone)
            typeof(Trigger_PawnCondition), // kept for backward compat
        };

        /// <summary>Category labels for UI grouping in trigger picker menus.</summary>
        public static readonly Dictionary<Type, string> Categories = new Dictionary<Type, string>
        {
            // Generic
            { typeof(Trigger_ThingCount),          "Generic" },
            { typeof(Trigger_PawnState),           "Generic" },
            { typeof(Trigger_PawnProperty),        "Generic" },
            { typeof(Trigger_MapState),            "Generic" },
            { typeof(Trigger_Variable),            "Generic" },
            { typeof(Trigger_ShuttleState),        "Generic" },
            { typeof(Trigger_PawnCondition),       "Generic" },
            // Combat
            { typeof(Trigger_UnderAttack),         "Combat" },
            { typeof(Trigger_ColonistDowned),      "Combat" },
            { typeof(Trigger_FireOnMap),           "Combat" },
            { typeof(Trigger_EnemyCount),          "Combat" },
            { typeof(Trigger_MechanoidPresent),    "Combat" },
            { typeof(Trigger_RaidIncoming),        "Combat" },
            { typeof(Trigger_ThreatLevel),         "Combat" },
            // Colony
            { typeof(Trigger_FoodLow),             "Colony" },
            { typeof(Trigger_ItemCount),           "Colony" },
            { typeof(Trigger_PawnMoodLow),         "Colony" },
            { typeof(Trigger_ColonistIdle),        "Colony" },
            { typeof(Trigger_PowerFailure),        "Colony" },
            { typeof(Trigger_SeasonIs),            "Colony" },
            { typeof(Trigger_TimeOfDay),           "Colony" },
            { typeof(Trigger_WeatherIs),           "Colony" },
            { typeof(Trigger_ColonistCount),       "Colony" },
            { typeof(Trigger_ResearchQueueEmpty),  "Colony" },
            { typeof(Trigger_BedCapacity),         "Colony" },
            { typeof(Trigger_MentalBreak),         "Colony" },
            { typeof(Trigger_Interval),            "Colony" },
            { typeof(Trigger_ElectricityLevel),    "Colony" },
            { typeof(Trigger_CropState),           "Colony" },
            { typeof(Trigger_RoomStat),            "Colony" },
            { typeof(Trigger_ResearchComplete),    "Colony" },
            { typeof(Trigger_ColonyMood),          "Colony" },
            { typeof(Trigger_QuestActive),         "Colony" },
            // Economy
            { typeof(Trigger_WealthAbove),         "Economy" },
            { typeof(Trigger_StockpileItem),       "Economy" },
            { typeof(Trigger_TraderArrived),       "Economy" },
            { typeof(Trigger_DrillResourceAbove),  "Economy" },
            // Social
            { typeof(Trigger_FactionGoodwillBelow),"Social" },
            { typeof(Trigger_PrisonerPresent),     "Social" },
            { typeof(Trigger_OrbitalTraderPresent),"Social" },
            { typeof(Trigger_NeutralFactionNearby),"Social" },
            { typeof(Trigger_VisitorPresent),      "Social" },
            { typeof(Trigger_CanContactFaction),   "Social" },
            // Medical
            { typeof(Trigger_PawnHasInjury),       "Medical" },
            { typeof(Trigger_PawnHasDisease),      "Medical" },
            { typeof(Trigger_PawnBloodLoss),       "Medical" },
            { typeof(Trigger_PawnToxicityHigh),    "Medical" },
            // Animals
            { typeof(Trigger_AnimalTamable),       "Animals" },
            { typeof(Trigger_AnimalOverpopulated), "Animals" },
            { typeof(Trigger_AnimalGearWornOut),   "Animals" },
            { typeof(Trigger_AnimalMissingHediff), "Animals" },
            // Misc
            { typeof(Trigger_HasSkillTrainer),     "Misc" },
            { typeof(Trigger_SkillTrainerAvailable),"Misc" },
            { typeof(Trigger_SurplusSilver),       "Misc" },
        };

        public static AutomationTrigger CreateInstance(Type type)
            => (AutomationTrigger)Activator.CreateInstance(type);

        private static Dictionary<Type, string> _labelCache;

        public static string GetLabel(Type type)
        {
            _labelCache ??= new Dictionary<Type, string>();
            if (!_labelCache.TryGetValue(type, out string label))
            {
                try { label = CreateInstance(type).Label; }
                catch { label = type.Name; }
                _labelCache[type] = label;
            }
            return label;
        }

        public static string GetCategory(Type type)
            => Categories.TryGetValue(type, out string cat) ? cat : "Other";
    }
}
