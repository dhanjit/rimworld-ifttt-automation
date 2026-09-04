using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Verse;

namespace RimWorldIFTTT
{
    /// <summary>
    /// Serializes/deserializes automation rules to/from XML strings for import/export.
    /// This enables rule sharing between players via copy-paste.
    ///
    /// Format:
    ///   &lt;IFTTTRules version="2"&gt;
    ///     &lt;Rule name="..." category="..." priority="..." ...&gt;
    ///       &lt;TriggerGroup mode="All"&gt;
    ///         &lt;Trigger type="Trigger_ThingCount" negate="false"&gt;
    ///           &lt;field name="defName" value="Steel" /&gt;
    ///         &lt;/Trigger&gt;
    ///       &lt;/TriggerGroup&gt;
    ///       &lt;Actions&gt;
    ///         &lt;Action type="Action_SetForbidden"&gt;
    ///           &lt;field name="defName" value="Steel" /&gt;
    ///         &lt;/Action&gt;
    ///       &lt;/Actions&gt;
    ///     &lt;/Rule&gt;
    ///   &lt;/IFTTTRules&gt;
    /// </summary>
    public static class RuleSerializer
    {
        private const int FormatVersion = 3;

        /// <summary>
        /// Export rules to an XML string that can be copied and shared.
        /// </summary>
        public static string ExportRules(IEnumerable<AutomationRule> rules)
        {
            var root = new XElement("IFTTTRules", new XAttribute("version", FormatVersion));

            foreach (AutomationRule rule in rules)
            {
                var ruleEl = new XElement("Rule",
                    new XAttribute("name", rule.name ?? ""),
                    new XAttribute("category", rule.category.ToString()),
                    new XAttribute("priority", rule.priority),
                    new XAttribute("cooldownTicks", rule.cooldownTicks),
                    new XAttribute("checkFrequencyTicks", rule.checkFrequencyTicks),
                    new XAttribute("oneShotRule", rule.oneShotRule),
                    new XAttribute("maxFires", rule.maxFires),
                    new XAttribute("enabled", rule.enabled));

                if (!string.IsNullOrEmpty(rule.notes))
                    ruleEl.Add(new XAttribute("notes", rule.notes));

                // Trigger groups
                foreach (TriggerGroup group in rule.triggerGroups)
                {
                    var groupEl = new XElement("TriggerGroup",
                        new XAttribute("mode", group.mode.ToString()));

                    foreach (TriggerEntry entry in group.triggers)
                    {
                        var trigEl = new XElement("Trigger",
                            new XAttribute("type", entry.trigger.GetType().Name),
                            new XAttribute("negate", entry.negate));
                        SerializeFields(trigEl, entry.trigger);
                        groupEl.Add(trigEl);
                    }
                    ruleEl.Add(groupEl);
                }

                // Actions
                var actionsEl = new XElement("Actions");
                for (int i = 0; i < rule.actions.Count; i++)
                {
                    var actEl = new XElement("Action",
                        new XAttribute("type", rule.actions[i].GetType().Name));
                    SerializeFields(actEl, rule.actions[i]);
                    actionsEl.Add(actEl);
                }
                ruleEl.Add(actionsEl);

                // Action guards (parallel to Actions)
                if (rule.actionGuards.Count > 0)
                {
                    var guardsEl = new XElement("ActionGuards");
                    for (int i = 0; i < rule.actionGuards.Count; i++)
                    {
                        var guard = rule.GetActionGuard(i);
                        if (guard != null)
                        {
                            var gEl = new XElement("Guard",
                                new XAttribute("index", i),
                                new XAttribute("type", guard.GetType().Name));
                            SerializeFields(gEl, guard);
                            guardsEl.Add(gEl);
                        }
                    }
                    if (guardsEl.HasElements)
                        ruleEl.Add(guardsEl);
                }

                // Else actions
                if (rule.elseActions.Count > 0)
                {
                    var elseEl = new XElement("ElseActions");
                    foreach (var act in rule.elseActions)
                    {
                        var actEl = new XElement("Action",
                            new XAttribute("type", act.GetType().Name));
                        SerializeFields(actEl, act);
                        elseEl.Add(actEl);
                    }
                    ruleEl.Add(elseEl);
                }

                // Else action guards (parallel to ElseActions)
                if (rule.elseActionGuards.Count > 0)
                {
                    var elseGuardsEl = new XElement("ElseActionGuards");
                    for (int i = 0; i < rule.elseActionGuards.Count; i++)
                    {
                        var guard = rule.GetElseActionGuard(i);
                        if (guard != null)
                        {
                            var gEl = new XElement("Guard",
                                new XAttribute("index", i),
                                new XAttribute("type", guard.GetType().Name));
                            SerializeFields(gEl, guard);
                            elseGuardsEl.Add(gEl);
                        }
                    }
                    if (elseGuardsEl.HasElements)
                        ruleEl.Add(elseGuardsEl);
                }

                root.Add(ruleEl);
            }

            return root.ToString();
        }

        /// <summary>
        /// Import rules from an XML string. Returns list of imported rules.
        /// </summary>
        public static List<AutomationRule> ImportRules(string xml)
        {
            var result = new List<AutomationRule>();

            try
            {
                var root = XElement.Parse(xml);
                if (root.Name != "IFTTTRules") return result;

                foreach (var ruleEl in root.Elements("Rule"))
                {
                    var rule = new AutomationRule();
                    rule.name = (string)ruleEl.Attribute("name") ?? "Imported Rule";
                    rule.priority = (int?)ruleEl.Attribute("priority") ?? 50;
                    rule.cooldownTicks = (int?)ruleEl.Attribute("cooldownTicks") ?? 2500;
                    rule.checkFrequencyTicks = (int?)ruleEl.Attribute("checkFrequencyTicks") ?? 2500;
                    rule.oneShotRule = (bool?)ruleEl.Attribute("oneShotRule") ?? false;
                    rule.maxFires = (int?)ruleEl.Attribute("maxFires") ?? 0;
                    rule.enabled = (bool?)ruleEl.Attribute("enabled") ?? true;
                    rule.notes = (string)ruleEl.Attribute("notes") ?? "";

                    string catStr = (string)ruleEl.Attribute("category") ?? "Custom";
                    if (Enum.TryParse(catStr, out RuleCategory cat))
                        rule.category = cat;

                    // Trigger groups
                    rule.triggerGroups.Clear();
                    foreach (var groupEl in ruleEl.Elements("TriggerGroup"))
                    {
                        var group = new TriggerGroup();
                        string modeStr = (string)groupEl.Attribute("mode") ?? "All";
                        if (Enum.TryParse(modeStr, out TriggerMode mode))
                            group.mode = mode;

                        foreach (var trigEl in groupEl.Elements("Trigger"))
                        {
                            string typeName = (string)trigEl.Attribute("type") ?? "";
                            Type trigType = FindTriggerType(typeName);
                            if (trigType == null) continue;

                            AutomationTrigger trigger = TriggerRegistry.CreateInstance(trigType);
                            DeserializeFields(trigEl, trigger);

                            group.triggers.Add(new TriggerEntry
                            {
                                trigger = trigger,
                                negate = (bool?)trigEl.Attribute("negate") ?? false
                            });
                        }
                        rule.triggerGroups.Add(group);
                    }

                    // Actions
                    var actionsEl = ruleEl.Element("Actions");
                    if (actionsEl != null)
                    {
                        foreach (var actEl in actionsEl.Elements("Action"))
                        {
                            string typeName = (string)actEl.Attribute("type") ?? "";
                            Type actType = FindActionType(typeName);
                            if (actType == null) continue;

                            AutomationAction action = ActionRegistry.CreateInstance(actType);
                            DeserializeFields(actEl, action);
                            rule.actions.Add(action);
                        }
                    }

                    // Action guards
                    var guardsEl = ruleEl.Element("ActionGuards");
                    if (guardsEl != null)
                    {
                        foreach (var gEl in guardsEl.Elements("Guard"))
                        {
                            int idx = (int?)gEl.Attribute("index") ?? -1;
                            string typeName = (string)gEl.Attribute("type") ?? "";
                            if (idx < 0) continue;
                            Type trigType = FindTriggerType(typeName);
                            if (trigType == null) continue;

                            AutomationTrigger guard = TriggerRegistry.CreateInstance(trigType);
                            DeserializeFields(gEl, guard);
                            rule.SetActionGuard(idx, guard);
                        }
                    }

                    // Else actions
                    var elseEl = ruleEl.Element("ElseActions");
                    if (elseEl != null)
                    {
                        foreach (var actEl in elseEl.Elements("Action"))
                        {
                            string typeName = (string)actEl.Attribute("type") ?? "";
                            Type actType = FindActionType(typeName);
                            if (actType == null) continue;

                            AutomationAction action = ActionRegistry.CreateInstance(actType);
                            DeserializeFields(actEl, action);
                            rule.elseActions.Add(action);
                        }
                    }

                    // Else action guards
                    var elseGuardsEl = ruleEl.Element("ElseActionGuards");
                    if (elseGuardsEl != null)
                    {
                        foreach (var gEl in elseGuardsEl.Elements("Guard"))
                        {
                            int idx = (int?)gEl.Attribute("index") ?? -1;
                            string typeName = (string)gEl.Attribute("type") ?? "";
                            if (idx < 0) continue;
                            Type trigType = FindTriggerType(typeName);
                            if (trigType == null) continue;

                            AutomationTrigger guard = TriggerRegistry.CreateInstance(trigType);
                            DeserializeFields(gEl, guard);
                            rule.SetElseActionGuard(idx, guard);
                        }
                    }

                    result.Add(rule);
                }
            }
            catch (Exception e)
            {
                Log.Error($"[IFTTT] Failed to import rules: {e.Message}");
            }

            return result;
        }

        // ── Serialization helpers ──────────────────────────────────────────

        private static void SerializeFields(XElement parent, object obj)
        {
            foreach (var field in obj.GetType().GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                // Skip non-serializable or inherited base fields
                if (field.DeclaringType == typeof(AutomationTrigger) ||
                    field.DeclaringType == typeof(AutomationAction))
                    continue;

                object val = field.GetValue(obj);
                if (val == null) continue;

                string strVal;
                if (val is Enum e)
                    strVal = e.ToString();
                else if (val is float f)
                    strVal = f.ToString("R");
                else if (val is bool b)
                    strVal = b.ToString();
                else
                    strVal = val.ToString();

                parent.Add(new XElement("field",
                    new XAttribute("name", field.Name),
                    new XAttribute("type", field.FieldType.Name),
                    new XAttribute("value", strVal)));
            }
        }

        private static void DeserializeFields(XElement parent, object obj)
        {
            foreach (var fieldEl in parent.Elements("field"))
            {
                string name = (string)fieldEl.Attribute("name") ?? "";
                string value = (string)fieldEl.Attribute("value") ?? "";

                var field = obj.GetType().GetField(name,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (field == null) continue;

                try
                {
                    if (field.FieldType == typeof(string))
                        field.SetValue(obj, value);
                    else if (field.FieldType == typeof(int))
                        field.SetValue(obj, int.Parse(value));
                    else if (field.FieldType == typeof(float))
                        field.SetValue(obj, float.Parse(value));
                    else if (field.FieldType == typeof(bool))
                        field.SetValue(obj, bool.Parse(value));
                    else if (field.FieldType.IsEnum)
                        field.SetValue(obj, Enum.Parse(field.FieldType, value));
                }
                catch (Exception ex)
                {
                    Log.Warning($"[IFTTT] Failed to deserialize field '{name}' (value='{value}'): {ex.Message}");
                }
            }
        }

        private static Type FindTriggerType(string name)
        {
            return TriggerRegistry.AllTypes.FirstOrDefault(t => t.Name == name);
        }

        private static Type FindActionType(string name)
        {
            return ActionRegistry.AllTypes.FirstOrDefault(t => t.Name == name);
        }
    }
}
