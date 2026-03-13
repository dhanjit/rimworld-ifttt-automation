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

        public static AutomationAction CreateInstance(Type type)
            => (AutomationAction)Activator.CreateInstance(type);

        public static string GetLabel(Type type)
        {
            try { return CreateInstance(type).Label; }
            catch { return type.Name; }
        }
    }
}
