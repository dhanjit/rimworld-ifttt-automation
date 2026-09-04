using System;
using System.Collections.Generic;
using RimWorldIFTTT.Actions;

namespace RimWorldIFTTT
{
    /// <summary>
    /// Central registry of all available action types.
    /// Organized by category; the UI uses the flat AllTypes list.
    /// </summary>
    public static class ActionRegistry
    {
        public static readonly List<Type> AllTypes = new List<Type>
        {
            // ── Original actions ──────────────────────────────────────────────
            typeof(Action_UseSkillTrainer),
            typeof(Action_DraftShooters),
            typeof(Action_CallAlliedTrader),
            typeof(Action_GiftSilver),
            typeof(Action_NotifyPlayer),

            // ── Combat ────────────────────────────────────────────────────────
            typeof(Action_DraftAllShooters),
            typeof(Action_UndraftAll),

            // ── Colony management ─────────────────────────────────────────────
            typeof(Action_SetAllowedArea),
            typeof(Action_SetWorkPriority),
            typeof(Action_TameAnimal),
            typeof(Action_SlaughterAnimal),
            typeof(Action_SetResearchProject),
            typeof(Action_SetPawnSchedule),
            typeof(Action_ToggleWorkType),
            typeof(Action_HaulToStockpile),
            typeof(Action_ForbidAllItems),
            typeof(Action_UseSkillTrainerOnBest),
            typeof(Action_ReplaceAnimalGear),
            typeof(Action_ApplySentienceCatalyst),

            // ── Social ────────────────────────────────────────────────────────
            typeof(Action_CheerUpPawn),
            typeof(Action_RecruitPrisoner),
            typeof(Action_ReleasePrisoner),
            typeof(Action_ContactOrbitalTrader),

            // ── Medical ───────────────────────────────────────────────────────
            typeof(Action_TendInjured),
            typeof(Action_RescuePawn),

            // ── Economy / Resource control ────────────────────────────────────
            typeof(Action_SetDeepDrillForbidden),

            // ── Notifications / Control ────────────────────────────────────────
            typeof(Action_PauseGame),
            typeof(Action_SendAlert),
            typeof(Action_DropSupplyDrop),

            // ── Pawn policy management ──────────────────────────────────────────
            typeof(Action_SetOutfit),          // assign apparel policy (outfit) to pawns
            typeof(Action_SetDrugPolicy),      // assign drug policy to pawns
            typeof(Action_SetFoodRestriction), // assign food restriction to pawns
            typeof(Action_SetHostilityResponse), // set flee/attack/ignore response
            typeof(Action_SetMedicalCare),     // set medical care level (no care → best)
            typeof(Action_DraftPawn),          // draft/undraft filtered pawns

            // ── Equipment management ────────────────────────────────────────────
            typeof(Action_EquipWeapon),        // equip specific weapon type on pawns
            typeof(Action_WearApparel),        // force pawns to wear specific apparel
            typeof(Action_RemoveApparel),      // remove worn apparel from pawns
            typeof(Action_Strip),              // strip prisoners/enemies/corpses

            // ── Prisoner management ─────────────────────────────────────────────
            typeof(Action_Arrest),             // arrest downed/visiting pawns
            typeof(Action_SetPrisonerInteraction), // set prisoner interaction mode (recruit/release/execute/convert/enslave)

            // ── Surgery / Medical ───────────────────────────────────────────────
            typeof(Action_QueueSurgery),       // queue surgical operation on pawns

            // ── Building operations ─────────────────────────────────────────────
            typeof(Action_Flick),              // flick power switches on/off
            typeof(Action_SetTargetFuelLevel), // set refuelable building target fuel
            typeof(Action_Uninstall),          // designate building for uninstallation
            typeof(Action_DeconstructBuilding), // designate building for deconstruction

            // ── Animal management ───────────────────────────────────────────────
            typeof(Action_TrainAnimal),        // enable/disable training for animals
            typeof(Action_SetAnimalMaster),    // assign master to colony animals
            typeof(Action_ReleaseAnimalToWild), // designate animals for release

            // ── Colony activities ───────────────────────────────────────────────
            typeof(Action_StartGathering),     // start party/gathering for mood boost
            typeof(Action_CleanArea),          // trigger cleaning in specific area
            typeof(Action_BanishPawn),         // banish lowest-mood colonist

            // ── Combat / Defense ────────────────────────────────────────────────
            typeof(Action_FireAtWill),         // toggle turret fire-at-will / hold fire
            typeof(Action_CancelDesignation),  // cancel all designations of a type

            // ── Pawn self-management ────────────────────────────────────────────
            typeof(Action_SelfTend),           // toggle self-tend for colonists
            typeof(Action_ConsumeThing),       // force pawns to consume food/drug/medicine

            // ── Generic (mod-agnostic, configurable) ──────────────────────────
            typeof(Action_UseItemOnPawn),
            typeof(Action_CastAbility),
            typeof(Action_SetForbidden),
            typeof(Action_SetVariable),    // state machine: write a named numeric variable
            typeof(Action_Designate),       // generic: place any designation (mine, hunt, cut, etc.)
            typeof(Action_ShuttleControl), // shuttle: launch, hold, unload transport ships (DLC)
            typeof(Action_LoadShuttle),    // shuttle: queue items for loading into shuttle (DLC)
        };

        /// <summary>Category labels for UI grouping in action picker menus.</summary>
        public static readonly Dictionary<Type, string> Categories = new Dictionary<Type, string>
        {
            // Generic
            { typeof(Action_UseItemOnPawn),        "Generic" },
            { typeof(Action_CastAbility),          "Generic" },
            { typeof(Action_SetForbidden),         "Generic" },
            { typeof(Action_SetVariable),          "Generic" },
            { typeof(Action_Designate),            "Generic" },
            { typeof(Action_ShuttleControl),       "Generic" },
            { typeof(Action_LoadShuttle),          "Generic" },
            // Combat
            { typeof(Action_DraftShooters),        "Combat" },
            { typeof(Action_DraftAllShooters),     "Combat" },
            { typeof(Action_UndraftAll),           "Combat" },
            { typeof(Action_DraftPawn),            "Combat" },
            { typeof(Action_FireAtWill),           "Combat" },
            // Pawn Policies
            { typeof(Action_SetAllowedArea),       "Pawn Policies" },
            { typeof(Action_SetWorkPriority),      "Pawn Policies" },
            { typeof(Action_SetPawnSchedule),      "Pawn Policies" },
            { typeof(Action_ToggleWorkType),       "Pawn Policies" },
            { typeof(Action_SetOutfit),            "Pawn Policies" },
            { typeof(Action_SetDrugPolicy),        "Pawn Policies" },
            { typeof(Action_SetFoodRestriction),   "Pawn Policies" },
            { typeof(Action_SetHostilityResponse), "Pawn Policies" },
            { typeof(Action_SetMedicalCare),       "Pawn Policies" },
            { typeof(Action_SelfTend),             "Pawn Policies" },
            // Equipment
            { typeof(Action_EquipWeapon),          "Equipment" },
            { typeof(Action_WearApparel),          "Equipment" },
            { typeof(Action_RemoveApparel),        "Equipment" },
            { typeof(Action_Strip),                "Equipment" },
            // Animals
            { typeof(Action_TameAnimal),           "Animals" },
            { typeof(Action_SlaughterAnimal),      "Animals" },
            { typeof(Action_ReplaceAnimalGear),    "Animals" },
            { typeof(Action_ApplySentienceCatalyst),"Animals" },
            { typeof(Action_TrainAnimal),          "Animals" },
            { typeof(Action_SetAnimalMaster),      "Animals" },
            { typeof(Action_ReleaseAnimalToWild),  "Animals" },
            // Prisoners
            { typeof(Action_Arrest),               "Prisoners" },
            { typeof(Action_SetPrisonerInteraction),"Prisoners" },
            { typeof(Action_RecruitPrisoner),      "Prisoners" },
            { typeof(Action_ReleasePrisoner),      "Prisoners" },
            // Medical
            { typeof(Action_TendInjured),          "Medical" },
            { typeof(Action_RescuePawn),           "Medical" },
            { typeof(Action_QueueSurgery),         "Medical" },
            { typeof(Action_ConsumeThing),         "Medical" },
            // Buildings
            { typeof(Action_Flick),                "Buildings" },
            { typeof(Action_SetTargetFuelLevel),   "Buildings" },
            { typeof(Action_Uninstall),            "Buildings" },
            { typeof(Action_DeconstructBuilding),  "Buildings" },
            // Colony
            { typeof(Action_SetResearchProject),   "Colony" },
            { typeof(Action_HaulToStockpile),      "Colony" },
            { typeof(Action_ForbidAllItems),       "Colony" },
            { typeof(Action_StartGathering),       "Colony" },
            { typeof(Action_CleanArea),            "Colony" },
            { typeof(Action_BanishPawn),           "Colony" },
            { typeof(Action_CancelDesignation),    "Colony" },
            // Economy
            { typeof(Action_SetDeepDrillForbidden),"Economy" },
            { typeof(Action_CallAlliedTrader),     "Economy" },
            { typeof(Action_GiftSilver),           "Economy" },
            { typeof(Action_ContactOrbitalTrader), "Economy" },
            { typeof(Action_DropSupplyDrop),       "Economy" },
            // Social
            { typeof(Action_CheerUpPawn),          "Social" },
            // Notifications
            { typeof(Action_NotifyPlayer),         "Notifications" },
            { typeof(Action_PauseGame),            "Notifications" },
            { typeof(Action_SendAlert),            "Notifications" },
            // Legacy
            { typeof(Action_UseSkillTrainer),      "Legacy" },
            { typeof(Action_UseSkillTrainerOnBest),"Legacy" },
        };

        public static AutomationAction CreateInstance(Type type)
            => (AutomationAction)Activator.CreateInstance(type);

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
