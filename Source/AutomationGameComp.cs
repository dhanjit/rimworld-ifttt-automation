using System;
using System.Collections.Generic;
using Verse;

namespace RimWorldIFTTT
{
    /// <summary>
    /// Heart of the mod. GameComponent that:
    ///  - Stores all automation rules per save file.
    ///  - Polls rules every checkIntervalTicks (global baseline, default 250).
    ///  - Each rule is only evaluated when its own checkFrequencyTicks has elapsed
    ///    since its last evaluation (per-rule frequency gate).
    ///  - Supports multi-settlement (AnyHomeMap / AllHomeMaps / SpecificMap scope).
    ///  - Tracks a session log of recent firing events.
    /// </summary>
    public class AutomationGameComp : GameComponent
    {
        // ── Config ────────────────────────────────────────────────────────────
        /// <summary>
        /// Global polling resolution (ticks). The game component wakes up this
        /// often to poll rules. Individual rules gate themselves further via their
        /// own checkFrequencyTicks. Default 250 ≈ 4 real-seconds at 1× speed.
        /// </summary>
        public int checkIntervalTicks = 250;

        /// <summary>Whether to log every rule evaluation (verbose mode for debugging).</summary>
        public bool verboseLogging = false;

        // ── Rule data ─────────────────────────────────────────────────────────
        public List<AutomationRule> rules = new List<AutomationRule>();

        // ── Cached sorted rules (invalidated when rules change) ──────────────
        [System.NonSerialized] private List<AutomationRule> _sortedRulesCache;
        [System.NonSerialized] private bool _rulesDirty = true;
        [System.NonSerialized] private readonly List<Map> _homeMapCache = new List<Map>();

        /// <summary>Mark the sorted-rule cache as stale. Call when rules are added/removed/reordered.</summary>
        public void InvalidateRuleSort() => _rulesDirty = true;

        // ── State Machine Variables ───────────────────────────────────────────
        /// <summary>
        /// Named numeric variables persisted with the save file.
        /// Shared globally across all rules and all maps — the engine of the IFTTT state machine.
        /// Written by <c>Action_SetVariable</c>; read by <c>Trigger_Variable</c>.
        /// </summary>
        public Dictionary<string, float> numericVars = new Dictionary<string, float>();

        /// <summary>Get a named variable, or <paramref name="defaultValue"/> if not set.</summary>
        public float GetVar(string name, float defaultValue = 0f)
            => numericVars.TryGetValue(name, out float v) ? v : defaultValue;

        /// <summary>Set a named variable.</summary>
        public void SetVar(string name, float value) => numericVars[name] = value;

        /// <summary>Remove a named variable (returns it to the "not set" state).</summary>
        public void ResetVar(string name) => numericVars.Remove(name);

        /// <summary>True if the named variable has been set at least once.</summary>
        public bool HasVar(string name) => numericVars.ContainsKey(name);

        // ── Session log (not saved) ───────────────────────────────────────────
        /// <summary>Ring-buffer of recent fire events for the UI log panel.</summary>
        [System.NonSerialized]
        public readonly List<RuleFireEvent> recentEvents = new List<RuleFireEvent>();
        private const int MaxLogEvents = 100;

        // ── Constructor ───────────────────────────────────────────────────────
        public AutomationGameComp(Game game) { }

        // ── Static accessor ───────────────────────────────────────────────────
        public static AutomationGameComp Instance
            => Verse.Current.Game?.GetComponent<AutomationGameComp>();

        // ── Sorted rule view ──────────────────────────────────────────────────
        public List<AutomationRule> RulesSortedByPriority
        {
            get
            {
                if (_rulesDirty || _sortedRulesCache == null)
                {
                    _sortedRulesCache = new List<AutomationRule>(rules);
                    _sortedRulesCache.Sort((a, b) => a.priority.CompareTo(b.priority));
                    _rulesDirty = false;
                }
                return _sortedRulesCache;
            }
        }

        // ── Tick ──────────────────────────────────────────────────────────────
        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;

            // Global polling gate — cheap early-out most ticks.
            if (tick % checkIntervalTicks != 0) return;

            // Collect all player home maps once — reuse list to avoid allocation.
            _homeMapCache.Clear();
            var allMaps = Find.Maps;
            for (int mi = 0; mi < allMaps.Count; mi++)
                if (allMaps[mi].IsPlayerHome) _homeMapCache.Add(allMaps[mi]);

            if (_homeMapCache.Count == 0) return;

            var sortedRules = RulesSortedByPriority;
            for (int ri = 0; ri < sortedRules.Count; ri++)
            {
                AutomationRule rule = sortedRules[ri];

                // Per-rule frequency gate: skip until enough time has elapsed.
                if (!rule.IsDueForCheck(tick))
                {
                    if (verboseLogging)
                        Log.Message($"[IFTTT][v] Skipping '{rule.name}' (next check in " +
                                    $"{rule.checkFrequencyTicks - (tick - rule.lastCheckedTick)} ticks).");
                    continue;
                }

                // Mark as checked now, regardless of whether it fires.
                rule.lastCheckedTick = tick;

                try
                {
                    EvaluateRuleOnMaps(rule, _homeMapCache, tick);
                }
                catch (Exception ex)
                {
                    Log.Error($"[IFTTT] Exception evaluating rule '{rule.name}': {ex}");
                }
            }
        }

        /// <summary>
        /// Dispatches rule evaluation to the correct map(s) based on <see cref="RuleMapScope"/>.
        /// </summary>
        private void EvaluateRuleOnMaps(AutomationRule rule, List<Map> homeMaps, int tick)
        {
            switch (rule.mapScope)
            {
                // ── AnyHomeMap (legacy / default) ─────────────────────────────
                // Fire on the "primary" home map — the one RimWorld considers first.
                // Shares a single global cooldown. Backward-compatible with single-colony saves.
                case RuleMapScope.AnyHomeMap:
                {
                    Map map = Find.AnyPlayerHomeMap;
                    if (map == null) return;

                    if (verboseLogging)
                        Log.Message($"[IFTTT][v] Evaluating '{rule.name}' (AnyHomeMap)...");

                    if (rule.TryFire(map, tick))
                        LogEvent(rule, tick, map);
                    break;
                }

                // ── AllHomeMaps ───────────────────────────────────────────────
                // Evaluate independently on every loaded player home map.
                // Each settlement has its own per-tile cooldown.
                case RuleMapScope.AllHomeMaps:
                {
                    if (verboseLogging)
                        Log.Message($"[IFTTT][v] Evaluating '{rule.name}' (AllHomeMaps, {homeMaps.Count} maps)...");

                    foreach (Map map in homeMaps)
                    {
                        try
                        {
                            if (rule.TryFireOnTile(map, tick, map.Tile))
                                LogEvent(rule, tick, map);
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"[IFTTT] Exception evaluating rule '{rule.name}' on tile {map.Tile}: {ex}");
                        }
                    }
                    break;
                }

                // ── SpecificMap ───────────────────────────────────────────────
                // Fire only on the settlement with the configured world tile.
                // Silently skips if that tile's map isn't currently loaded.
                case RuleMapScope.SpecificMap:
                {
                    Map map = null;
                    for (int i = 0; i < homeMaps.Count; i++)
                        if (homeMaps[i].Tile == rule.specificMapTile) { map = homeMaps[i]; break; }
                    if (map == null)
                    {
                        if (verboseLogging)
                            Log.Message($"[IFTTT][v] Rule '{rule.name}' (SpecificMap tile {rule.specificMapTile}): map not loaded, skipping.");
                        return;
                    }

                    if (verboseLogging)
                    {
                        string mapLabel = map.Parent?.Label ?? $"tile {map.Tile}";
                        Log.Message($"[IFTTT][v] Evaluating '{rule.name}' (SpecificMap: {mapLabel})...");
                    }

                    if (rule.TryFire(map, tick))
                        LogEvent(rule, tick, map);
                    break;
                }
            }
        }

        private void LogEvent(AutomationRule rule, int tick, Map map = null)
        {
            string mapName = map?.Parent?.Label
                ?? (map != null ? $"tile {map.Tile}" : null);

            recentEvents.Add(new RuleFireEvent
            {
                ruleName  = rule.name,
                category  = rule.category,
                tick      = tick,
                timestamp = DateTime.Now.ToString("HH:mm:ss"),
                mapName   = mapName,
            });
            if (recentEvents.Count > MaxLogEvents)
                recentEvents.RemoveAt(0);
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        public List<AutomationRule> GetRulesByCategory(RuleCategory cat)
        {
            if (cat == RuleCategory.All) return rules;
            var result = new List<AutomationRule>();
            for (int i = 0; i < rules.Count; i++)
                if (rules[i].category == cat) result.Add(rules[i]);
            return result;
        }

        public AutomationRule AddNewRule(string name = "New Rule",
            RuleCategory cat = RuleCategory.Custom)
        {
            var rule = new AutomationRule { name = name, category = cat };
            rules.Add(rule);
            _rulesDirty = true;
            return rule;
        }

        /// <summary>
        /// Duplicates a rule by creating a deep clone via <see cref="AutomationRule.Clone"/>.
        /// The copy starts disabled and with reset fire counters/timestamps.
        /// Inserted immediately after the source in the list.
        /// </summary>
        public void DuplicateRule(AutomationRule src)
        {
            AutomationRule copy = src.Clone();
            copy.name           = src.name + " (copy)";
            copy.enabled        = false;
            // Runtime state already zeroed by Clone(); explicit reset for safety:
            copy.totalFireCount  = 0;
            copy.sessionFireCount = 0;
            copy.lastFiredTick   = -999999;
            copy.lastCheckedTick = -999999;

            int idx = rules.IndexOf(src);
            rules.Insert(idx + 1, copy);
            _rulesDirty = true;
        }

        // ── Save format version ──────────────────────────────────────────────
        private int saveFormatVersion = 3;

        // ── IExposable ────────────────────────────────────────────────────────
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref saveFormatVersion,  "saveFormatVersion",  1);
            Scribe_Values.Look(ref checkIntervalTicks, "checkIntervalTicks", 250);
            Scribe_Values.Look(ref verboseLogging,     "verboseLogging",     false);
            Scribe_Collections.Look(ref rules, "rules", LookMode.Deep);

            // State machine variables — persisted as a simple string→float dictionary.
            Scribe_Collections.Look(ref numericVars, "numericVars", LookMode.Value, LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                rules       ??= new List<AutomationRule>();
                numericVars ??= new Dictionary<string, float>();
                _rulesDirty  = true;

                // Validate rules on load — disable any with invalid state
                ValidateRulesOnLoad();

                // Update save format for next write
                saveFormatVersion = 3;
            }
        }

        /// <summary>
        /// Validates rules after loading. Disables rules with corrupted/invalid state
        /// and logs warnings to prevent NPEs during evaluation.
        /// </summary>
        private void ValidateRulesOnLoad()
        {
            for (int i = rules.Count - 1; i >= 0; i--)
            {
                AutomationRule rule = rules[i];
                if (rule == null)
                {
                    Log.Warning($"[IFTTT] Removed null rule at index {i}.");
                    rules.RemoveAt(i);
                    continue;
                }

                rule.triggerGroups    ??= new List<TriggerGroup>();
                rule.actions          ??= new List<AutomationAction>();
                rule.actionGuards     ??= new List<AutomationTrigger>();
                rule.elseActions      ??= new List<AutomationAction>();
                rule.elseActionGuards ??= new List<AutomationTrigger>();

                // Remove null triggers from groups
                for (int gi = 0; gi < rule.triggerGroups.Count; gi++)
                {
                    TriggerGroup grp = rule.triggerGroups[gi];
                    if (grp == null)
                    {
                        rule.triggerGroups.RemoveAt(gi--);
                        Log.Warning($"[IFTTT] Removed null trigger group from rule '{rule.name}'.");
                        continue;
                    }
                    grp.triggers ??= new List<TriggerEntry>();
                }

                // Remove null actions
                for (int ai = rule.actions.Count - 1; ai >= 0; ai--)
                {
                    if (rule.actions[ai] == null)
                    {
                        rule.actions.RemoveAt(ai);
                        if (ai < rule.actionGuards.Count) rule.actionGuards.RemoveAt(ai);
                        Log.Warning($"[IFTTT] Removed null action from rule '{rule.name}'.");
                    }
                }

                for (int ai = rule.elseActions.Count - 1; ai >= 0; ai--)
                {
                    if (rule.elseActions[ai] == null)
                    {
                        rule.elseActions.RemoveAt(ai);
                        if (ai < rule.elseActionGuards.Count) rule.elseActionGuards.RemoveAt(ai);
                        Log.Warning($"[IFTTT] Removed null else-action from rule '{rule.name}'.");
                    }
                }
            }
        }
    }

    // ── Event log entry ───────────────────────────────────────────────────────
    public struct RuleFireEvent
    {
        public string       ruleName;
        public RuleCategory category;
        public int          tick;
        public string       timestamp;
        /// <summary>Settlement name (or tile reference) for multi-map logging. Null in single-map mode.</summary>
        public string       mapName;
    }
}
