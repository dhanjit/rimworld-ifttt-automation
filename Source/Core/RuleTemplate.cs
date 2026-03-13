using System;
using System.Collections.Generic;
using RimWorldIFTTT.Actions;
using RimWorldIFTTT.Triggers;

namespace RimWorldIFTTT
{
    /// <summary>
    /// A pre-built rule configuration that users can add with one click.
    /// Templates define trigger/action combinations for common automation patterns.
    /// </summary>
    public class RuleTemplate
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public RuleCategory Category { get; set; }
        public Func<AutomationRule> CreateRule { get; set; }
    }

    /// <summary>
    /// Library of all pre-built rule templates, organized by category.
    /// Users select from these in the UI to quickly set up common automation.
    /// </summary>
    public static class RuleTemplateLibrary
    {
        public static List<RuleTemplate> AllTemplates { get; } = new List<RuleTemplate>
        {
            // ══════════════════════ COMBAT ══════════════════════
            new RuleTemplate
            {
                Name = "Auto-draft on raid",
                Description = "Draft all colonists when a raid is detected, undraft when threat ends.",
                Category = RuleCategory.Combat,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-draft on raid", category = RuleCategory.Combat, priority = 1 };
                    AddTrigger(rule, new Trigger_RaidIncoming());
                    rule.actions.Add(new Action_DraftPawn { pawnKind = PawnKindFilter.Colonist, draft = true });
                    rule.elseActions.Add(new Action_DraftPawn { pawnKind = PawnKindFilter.Colonist, draft = false });
                    rule.cooldownTicks = 500;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Restrict to home during raid",
                Description = "Restrict all colonists to Home area during attacks, unrestrict after.",
                Category = RuleCategory.Combat,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Restrict to home during raid", category = RuleCategory.Combat, priority = 2 };
                    AddTrigger(rule, new Trigger_UnderAttack());
                    rule.actions.Add(new Action_SetAllowedArea { pawnKind = PawnKindFilter.Colonist, areaLabel = "Home" });
                    rule.elseActions.Add(new Action_SetAllowedArea { pawnKind = PawnKindFilter.Colonist, areaLabel = "" });
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Flee when outgunned",
                Description = "Set hostility to flee when threat level exceeds 500 combat points.",
                Category = RuleCategory.Combat,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Flee when outgunned", category = RuleCategory.Combat, priority = 1 };
                    AddTrigger(rule, new Trigger_ThreatLevel { comparator = CountComparator.AtLeast, threshold = 500f });
                    rule.actions.Add(new Action_SetHostilityResponse { pawnKind = PawnKindFilter.Colonist, responseMode = RimWorld.HostilityResponseMode.Flee });
                    rule.elseActions.Add(new Action_SetHostilityResponse { pawnKind = PawnKindFilter.Colonist, responseMode = RimWorld.HostilityResponseMode.Attack });
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Auto-firefight",
                Description = "Set firefighting to highest priority when fire is on map.",
                Category = RuleCategory.Combat,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-firefight", category = RuleCategory.Combat, priority = 1 };
                    AddTrigger(rule, new Trigger_FireOnMap());
                    rule.actions.Add(new Action_SetWorkPriority { pawnKind = PawnKindFilter.Colonist, workTypeDefName = "Firefighter", priority = 1 });
                    rule.elseActions.Add(new Action_SetWorkPriority { pawnKind = PawnKindFilter.Colonist, workTypeDefName = "Firefighter", priority = 3 });
                    return rule;
                }
            },

            // ══════════════════════ COLONY MANAGEMENT ══════════════════════
            new RuleTemplate
            {
                Name = "Auto-tend injured",
                Description = "Automatically dispatch doctors to tend injured colonists.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-tend injured", category = RuleCategory.ColonyManagement, priority = 3 };
                    AddTrigger(rule, new Trigger_PawnHasInjury());
                    rule.actions.Add(new Action_TendInjured());
                    rule.cooldownTicks = 2500; // 1 hour cooldown
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Rescue downed colonists",
                Description = "Auto-rescue any downed colonist to a bed.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Rescue downed colonists", category = RuleCategory.ColonyManagement, priority = 2 };
                    AddTrigger(rule, new Trigger_ColonistDowned());
                    rule.actions.Add(new Action_RescuePawn());
                    rule.cooldownTicks = 1000;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Enable self-tend (no doctor)",
                Description = "When all doctors are downed, enable self-tend for colonists with medical skill >=6.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Enable self-tend (no doctor)", category = RuleCategory.ColonyManagement, priority = 2 };
                    AddTrigger(rule, new Trigger_ColonistDowned());
                    rule.actions.Add(new Action_SelfTend { pawnKind = PawnKindFilter.Colonist, enable = true, minMedicalSkill = 6 });
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Night shift schedule",
                Description = "Lower work priority at night (hour 22-6), restore during day.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Night shift schedule", category = RuleCategory.ColonyManagement, priority = 5 };
                    AddTrigger(rule, new Trigger_TimeOfDay { startHour = 22, endHour = 6 });
                    rule.actions.Add(new Action_SetPawnSchedule());
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Mood boost party",
                Description = "Throw a party when average colony mood drops below 35%.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Mood boost party", category = RuleCategory.ColonyManagement, priority = 8 };
                    AddTrigger(rule, new Trigger_ColonyMood { comparator = CountComparator.AtMost, threshold = 0.35f });
                    rule.actions.Add(new Action_StartGathering { gatheringDefName = "Party" });
                    rule.cooldownTicks = 60000; // 1 day cooldown
                    return rule;
                }
            },

            // ══════════════════════ ECONOMY ══════════════════════
            new RuleTemplate
            {
                Name = "Auto-haul when idle",
                Description = "Haul items to stockpile when a colonist is idle.",
                Category = RuleCategory.Economy,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-haul when idle", category = RuleCategory.Economy, priority = 7 };
                    AddTrigger(rule, new Trigger_ColonistIdle());
                    rule.actions.Add(new Action_HaulToStockpile());
                    rule.cooldownTicks = 2500;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Gift silver for goodwill",
                Description = "Gift 100 silver to nearest faction when goodwill drops below -10.",
                Category = RuleCategory.Economy,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Gift silver for goodwill", category = RuleCategory.Economy, priority = 9 };
                    AddTrigger(rule, new Trigger_FactionGoodwillBelow());
                    rule.actions.Add(new Action_GiftSilver());
                    rule.cooldownTicks = 150000; // ~2.5 days
                    return rule;
                }
            },

            // ══════════════════════ MEDICAL ══════════════════════
            new RuleTemplate
            {
                Name = "Emergency medical care",
                Description = "Set all colonists to 'Best' medical care when blood loss is detected.",
                Category = RuleCategory.Medical,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Emergency medical care", category = RuleCategory.Medical, priority = 1 };
                    AddTrigger(rule, new Trigger_PawnBloodLoss());
                    rule.actions.Add(new Action_SetMedicalCare { pawnKind = PawnKindFilter.Colonist, careLevel = RimWorld.MedicalCareCategory.Best });
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Auto-penoxycyline",
                Description = "Have colonists take penoxycyline when disease is detected on the map.",
                Category = RuleCategory.Medical,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-penoxycyline", category = RuleCategory.Medical, priority = 3 };
                    AddTrigger(rule, new Trigger_PawnHasDisease());
                    rule.actions.Add(new Action_ConsumeThing { pawnKind = PawnKindFilter.Colonist, thingDefName = "Penoxycyline" });
                    rule.cooldownTicks = 150000; // 2.5 days
                    return rule;
                }
            },

            // ══════════════════════ SOCIAL ══════════════════════
            new RuleTemplate
            {
                Name = "Auto-recruit prisoners",
                Description = "Set all prisoners to 'attempt recruit' mode.",
                Category = RuleCategory.Social,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-recruit prisoners", category = RuleCategory.Social, priority = 5 };
                    AddTrigger(rule, new Trigger_PrisonerPresent());
                    rule.actions.Add(new Action_SetPrisonerInteraction { interactionDefName = "AttemptRecruit" });
                    rule.cooldownTicks = 15000;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Strip captured raiders",
                Description = "Auto-strip all prisoners when they arrive.",
                Category = RuleCategory.Social,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Strip captured raiders", category = RuleCategory.Social, priority = 6 };
                    AddTrigger(rule, new Trigger_PrisonerPresent());
                    rule.actions.Add(new Action_Strip { targetKind = PawnKindFilter.Prisoner, includeDead = false });
                    rule.cooldownTicks = 5000;
                    return rule;
                }
            },

            // ══════════════════════ RESEARCH ══════════════════════
            new RuleTemplate
            {
                Name = "Alert on research complete",
                Description = "Pause game and notify when any research is completed.",
                Category = RuleCategory.Research,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Alert on research complete", category = RuleCategory.Research, priority = 5 };
                    AddTrigger(rule, new Trigger_ResearchQueueEmpty());
                    rule.actions.Add(new Action_PauseGame());
                    rule.actions.Add(new Action_NotifyPlayer());
                    rule.oneShotRule = true;
                    return rule;
                }
            },

            // ══════════════════════ NOTIFICATIONS ══════════════════════
            new RuleTemplate
            {
                Name = "Low power alert",
                Description = "Notify when battery charge drops below 200 Wd.",
                Category = RuleCategory.Notifications,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Low power alert", category = RuleCategory.Notifications, priority = 4 };
                    AddTrigger(rule, new Trigger_ElectricityLevel { comparator = CountComparator.AtMost, threshold = 200f });
                    rule.actions.Add(new Action_SendAlert());
                    rule.cooldownTicks = 15000;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Low food alert",
                Description = "Notify when food runs low.",
                Category = RuleCategory.Notifications,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Low food alert", category = RuleCategory.Notifications, priority = 4 };
                    AddTrigger(rule, new Trigger_FoodLow());
                    rule.actions.Add(new Action_SendAlert());
                    rule.cooldownTicks = 30000;
                    return rule;
                }
            },

            // ══════════════════════ ANIMALS ══════════════════════
            new RuleTemplate
            {
                Name = "Auto-slaughter overpopulation",
                Description = "Slaughter unbonded animals when population is too high.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-slaughter overpopulation", category = RuleCategory.ColonyManagement, priority = 7 };
                    AddTrigger(rule, new Trigger_AnimalOverpopulated());
                    rule.actions.Add(new Action_SlaughterAnimal { slaughterCount = 2, excludeBonded = true });
                    rule.cooldownTicks = 30000;
                    return rule;
                }
            },
            new RuleTemplate
            {
                Name = "Auto-tame wildlife",
                Description = "Tame tameable animals when a skilled handler is idle.",
                Category = RuleCategory.ColonyManagement,
                CreateRule = () =>
                {
                    var rule = new AutomationRule { name = "Auto-tame wildlife", category = RuleCategory.ColonyManagement, priority = 8 };
                    AddTrigger(rule, new Trigger_AnimalTamable());
                    AddTrigger(rule, new Trigger_ColonistIdle());
                    rule.actions.Add(new Action_TameAnimal());
                    rule.cooldownTicks = 15000;
                    return rule;
                }
            },
        };

        private static void AddTrigger(AutomationRule rule, AutomationTrigger trigger)
        {
            if (rule.triggerGroups.Count == 0)
                rule.triggerGroups.Add(new TriggerGroup());
            rule.triggerGroups[0].triggers.Add(new TriggerEntry { trigger = trigger, negate = false });
        }
    }
}
