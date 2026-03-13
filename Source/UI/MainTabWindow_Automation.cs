using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.UI
{
    /// <summary>
    /// Main IFTTT tab window.
    /// Layout:
    ///   Top: category filter tabs
    ///   Left (70%): rule list with checkbox / name+priority / trigger summary / action summary / edit/dupe/delete
    ///   Right (30%): recent fire event log panel (toggleable)
    ///   Footer: stats, Add Rule, Settings
    /// </summary>
    public class MainTabWindow_Automation : MainTabWindow
    {
        // ── Constants ─────────────────────────────────────────────────────────
        private const float RowH    = 40f;
        private const float TabH    = 28f;
        private const float FooterH = 36f;
        private const float LogW    = 260f;
        private const float ChkW    = 26f;
        private const float Pad     = 6f;
        private const float BtnW    = 64f;

        // ── State ─────────────────────────────────────────────────────────────
        private RuleCategory   selectedCategory = RuleCategory.All;
        private Vector2        ruleScrollPos;
        private Vector2        logScrollPos;
        private Vector2        varsScrollPos;
        private AutomationRule pendingDelete;
        private AutomationRule pendingEdit;
        private bool           showLog  = true;
        private bool           showVars = false;

        public override Vector2 RequestedTabSize => new Vector2(980f, 620f);

        private static AutomationGameComp GetComp() => AutomationGameComp.Instance;

        // ── DoWindowContents ──────────────────────────────────────────────────
        public override void DoWindowContents(Rect inRect)
        {
            pendingDelete = null;
            pendingEdit   = null;

            AutomationGameComp comp = GetComp();
            if (comp == null)
            {
                Widgets.Label(inRect, "Automation component not available. Load a save first.");
                return;
            }

            // Category tabs
            Rect tabRect = new Rect(inRect.x, inRect.y, inRect.width, TabH);
            DrawCategoryTabs(tabRect, comp);

            float bodyY = inRect.y + TabH + Pad;
            float bodyH = inRect.height - TabH - FooterH - Pad * 2f;

            bool  showSidebar = showLog || (showVars && comp.numericVars.Count > 0);
            float logPanelW  = showSidebar ? LogW : 0f;
            float ruleW      = inRect.width - logPanelW - (showSidebar ? Pad : 0f);

            Rect ruleArea = new Rect(inRect.x, bodyY, ruleW, bodyH);
            Rect logArea  = showSidebar
                ? new Rect(inRect.x + ruleW + Pad, bodyY, logPanelW, bodyH)
                : Rect.zero;

            List<AutomationRule> filtered = comp.GetRulesByCategory(selectedCategory);
            DrawRuleList(ruleArea, filtered, comp);

            if (showLog && showVars && comp.numericVars.Count > 0)
            {
                // Split right panel: log on top, variables on bottom
                float varsH = Math.Min(comp.numericVars.Count * 20f + 26f, logArea.height * 0.4f);
                Rect logSplit = new Rect(logArea.x, logArea.y, logArea.width, logArea.height - varsH - Pad);
                Rect varsSplit = new Rect(logArea.x, logArea.yMax - varsH, logArea.width, varsH);
                DrawLogPanel(logSplit, comp);
                DrawVariablesPanel(varsSplit, comp);
            }
            else if (showLog && showVars && comp.numericVars.Count == 0)
            {
                DrawLogPanel(logArea, comp);
            }
            else if (showLog)
            {
                DrawLogPanel(logArea, comp);
            }
            else if (showVars && comp.numericVars.Count > 0)
            {
                // Show variables in the log panel area even if log is hidden
                DrawVariablesPanel(logArea, comp);
            }

            DrawFooter(new Rect(inRect.x, inRect.yMax - FooterH, inRect.width, FooterH), comp);

            // Deferred actions (avoid mutating list while drawing)
            if (pendingDelete != null)
            {
                AutomationRule captured = pendingDelete;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    $"Delete rule '{captured.name}'?",
                    () => comp.rules.Remove(captured)));
            }
            if (pendingEdit != null)
                Find.WindowStack.Add(new Dialog_AddEditRule(comp, pendingEdit));
        }

        // ── Category tabs ─────────────────────────────────────────────────────
        private static readonly RuleCategory[] CategoryOrder =
        {
            RuleCategory.All, RuleCategory.Combat, RuleCategory.ColonyManagement,
            RuleCategory.Economy, RuleCategory.Social, RuleCategory.Medical,
            RuleCategory.Research, RuleCategory.Notifications, RuleCategory.Custom,
        };

        private static readonly Dictionary<RuleCategory, string> CategoryLabels = new Dictionary<RuleCategory, string>
        {
            { RuleCategory.All,              "All"      },
            { RuleCategory.Combat,           "Combat"   },
            { RuleCategory.ColonyManagement, "Colony"   },
            { RuleCategory.Economy,          "Economy"  },
            { RuleCategory.Social,           "Social"   },
            { RuleCategory.Medical,          "Medical"  },
            { RuleCategory.Research,         "Research" },
            { RuleCategory.Notifications,    "Alerts"   },
            { RuleCategory.Custom,           "Custom"   },
        };

        private void DrawCategoryTabs(Rect r, AutomationGameComp comp)
        {
            float rightBtnsW = BtnW * 2f + Pad;  // Log + Vars buttons
            float tabW = (r.width - rightBtnsW - Pad * 2f) / CategoryOrder.Length;
            float x    = r.x;

            foreach (RuleCategory cat in CategoryOrder)
            {
                bool active = cat == selectedCategory;
                int  count  = cat == RuleCategory.All
                    ? comp.rules.Count
                    : comp.rules.Count(rr => rr.category == cat);

                Rect tabR = new Rect(x, r.y, tabW - 2f, TabH);
                if (active) GUI.color = new Color(0.6f, 0.85f, 1f);
                if (Widgets.ButtonText(tabR, $"{CategoryLabels[cat]} ({count})"))
                    selectedCategory = cat;
                GUI.color = Color.white;
                x += tabW;
            }

            // Vars toggle (only visible when variables exist)
            if (comp.numericVars.Count > 0)
            {
                if (showVars) GUI.color = new Color(0.85f, 1f, 0.6f);
                if (Widgets.ButtonText(new Rect(r.xMax - BtnW * 2f - Pad - 2f, r.y, BtnW, TabH),
                    $"Vars ({comp.numericVars.Count})"))
                    showVars = !showVars;
                GUI.color = Color.white;
            }

            string logLabel = showLog ? "Log ▶" : "◀ Log";
            if (Widgets.ButtonText(new Rect(r.xMax - BtnW - 2f, r.y, BtnW, TabH), logLabel))
                showLog = !showLog;
        }

        // ── Rule list ─────────────────────────────────────────────────────────
        private void DrawRuleList(Rect listRect, List<AutomationRule> rules, AutomationGameComp comp)
        {
            float hdrH = 22f;
            DrawRuleColumnHeaders(new Rect(listRect.x, listRect.y, listRect.width, hdrH));

            Rect scrollArea  = new Rect(listRect.x, listRect.y + hdrH, listRect.width, listRect.height - hdrH);
            Rect viewContent = new Rect(0, 0, listRect.width - 20f, rules.Count * RowH);

            Widgets.BeginScrollView(scrollArea, ref ruleScrollPos, viewContent);
            for (int i = 0; i < rules.Count; i++)
            {
                Rect row = new Rect(0, i * RowH, viewContent.width, RowH);
                if (i % 2 == 0) Widgets.DrawAltRect(row);
                DrawRuleRow(row, rules[i], comp);
            }
            Widgets.EndScrollView();
        }

        private static void DrawRuleColumnHeaders(Rect r)
        {
            GUI.color = Color.gray;
            Widgets.DrawLineHorizontal(r.x, r.yMax - 1f, r.width);
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            float x = r.x + ChkW + Pad;
            Widgets.Label(new Rect(x,        r.y, 145f, r.height), "Name [Priority]");
            Widgets.Label(new Rect(x + 150f, r.y, 200f, r.height), "IF (Trigger)");
            Widgets.Label(new Rect(x + 355f, r.y, 180f, r.height), "THEN (Action)");
            Text.Font = GameFont.Small;
        }

        private void DrawRuleRow(Rect row, AutomationRule rule, AutomationGameComp comp)
        {
            float cx = row.x + Pad;
            float cy = row.y + (RowH - 24f) / 2f;

            Widgets.Checkbox(cx, cy, ref rule.enabled, size: 24f);
            cx += ChkW + Pad;

            // Name + priority
            GUI.color = rule.enabled ? Color.white : Color.gray;
            Widgets.Label(new Rect(cx, row.y + 2f, 142f, RowH - 4f),
                $"[{rule.priority}] {rule.name}".Truncate(142f));
            GUI.color = Color.white;
            cx += 150f;

            // Trigger summary (v2 groups)
            GUI.color = new Color(0.55f, 0.85f, 1f);
            int totalTriggers = rule.triggerGroups.Sum(g => g.triggers.Count);
            string trigSummary;
            if (totalTriggers == 0)
                trigSummary = "<none>";
            else if (rule.triggerGroups.Count == 1 && totalTriggers == 1)
            {
                var e = rule.triggerGroups[0].triggers[0];
                trigSummary = (e.negate ? "NOT " : "") + (e.trigger?.Label ?? "?");
            }
            else if (rule.triggerGroups.Count == 1)
            {
                string gMode = rule.triggerGroups[0].mode == TriggerMode.All ? "ALL" : "ANY";
                trigSummary = $"[{gMode}] {totalTriggers} triggers";
            }
            else
                trigSummary = $"{rule.triggerGroups.Count} groups, {totalTriggers} triggers";
            Widgets.Label(new Rect(cx, row.y + 2f, 198f, RowH - 4f), trigSummary.Truncate(198f));
            GUI.color = Color.white;
            cx += 205f;

            // Action summary
            GUI.color = new Color(0.55f, 1f, 0.6f);
            string actSummary = rule.actions.Count == 0
                ? "<none>"
                : rule.actions.Count == 1
                    ? rule.actions[0].Label
                    : $"{rule.actions.Count} actions";
            Widgets.Label(new Rect(cx, row.y + 2f, 175f, RowH - 4f), actSummary.Truncate(175f));
            GUI.color = Color.white;

            // Buttons (right-aligned)
            float rightX = row.xMax - BtnW * 3f - Pad * 3f;
            if (Widgets.ButtonText(new Rect(rightX, cy, BtnW, 26f), "Edit"))
                pendingEdit = rule;

            GUI.color = new Color(0.5f, 0.8f, 1f);
            if (Widgets.ButtonText(new Rect(rightX + BtnW + Pad, cy, BtnW, 26f), "Dupe"))
                comp.DuplicateRule(rule);
            GUI.color = Color.white;

            GUI.color = new Color(1f, 0.45f, 0.45f);
            if (Widgets.ButtonText(new Rect(rightX + BtnW * 2f + Pad * 2f, cy, BtnW, 26f), "Delete"))
                pendingDelete = rule;
            GUI.color = Color.white;
        }

        // ── Log panel ─────────────────────────────────────────────────────────
        private void DrawLogPanel(Rect r, AutomationGameComp comp)
        {
            GUI.color = new Color(0.18f, 0.18f, 0.22f);
            Widgets.DrawBox(r);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(r.x + 4f, r.y + 2f, r.width, 18f),
                $"Recent events ({comp.recentEvents.Count}):");
            Text.Font = GameFont.Small;

            Rect scrollArea  = new Rect(r.x, r.y + 22f, r.width, r.height - 22f);
            const float logRowH = 34f;
            Rect viewContent = new Rect(0, 0, r.width - 20f, comp.recentEvents.Count * logRowH);

            Widgets.BeginScrollView(scrollArea, ref logScrollPos, viewContent);

            var events = comp.recentEvents.AsEnumerable().Reverse().ToList();
            for (int i = 0; i < events.Count; i++)
            {
                RuleFireEvent ev = events[i];
                Rect          eR = new Rect(0, i * logRowH, viewContent.width, logRowH);
                if (i % 2 == 0) Widgets.DrawAltRect(eR);

                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.9f, 0.9f, 0.5f);
                string header = string.IsNullOrEmpty(ev.mapName)
                    ? $"{ev.timestamp} [{ev.category}]"
                    : $"{ev.timestamp} [{ev.category}] @ {ev.mapName}";
                Widgets.Label(new Rect(4f, eR.y + 2f, eR.width - 4f, 14f), header);
                GUI.color = Color.white;
                Widgets.Label(new Rect(4f, eR.y + 16f, eR.width - 4f, 16f),
                    ev.ruleName.Truncate(eR.width - 8f));
                Text.Font = GameFont.Small;
            }

            Widgets.EndScrollView();
        }

        // ── Variables panel ──────────────────────────────────────────────────
        private void DrawVariablesPanel(Rect r, AutomationGameComp comp)
        {
            GUI.color = new Color(0.15f, 0.2f, 0.15f);
            Widgets.DrawBox(r);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 18f),
                $"Variables ({comp.numericVars.Count}):");
            Text.Font = GameFont.Small;

            Rect scrollArea  = new Rect(r.x, r.y + 22f, r.width, r.height - 22f);
            const float varRowH = 20f;
            var sortedVars = comp.numericVars.OrderBy(kv => kv.Key).ToList();
            Rect viewContent = new Rect(0, 0, r.width - 20f, sortedVars.Count * varRowH);

            Widgets.BeginScrollView(scrollArea, ref varsScrollPos, viewContent);
            for (int i = 0; i < sortedVars.Count; i++)
            {
                var kv = sortedVars[i];
                Rect row = new Rect(0, i * varRowH, viewContent.width, varRowH);
                if (i % 2 == 0) Widgets.DrawAltRect(row);

                Text.Font = GameFont.Tiny;

                // Variable name (left, yellow)
                GUI.color = new Color(0.85f, 1f, 0.6f);
                Widgets.Label(new Rect(4f, row.y + 1f, row.width * 0.55f, varRowH - 2f),
                    kv.Key.Truncate(row.width * 0.55f - 8f));

                // Value (right, white)
                GUI.color = Color.white;
                string valStr = kv.Value == Math.Floor(kv.Value)
                    ? ((int)kv.Value).ToString()
                    : kv.Value.ToString("F2");
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(row.width * 0.55f, row.y + 1f, row.width * 0.45f - 4f, varRowH - 2f),
                    valStr);
                Text.Anchor = TextAnchor.UpperLeft;

                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        // ── Footer ────────────────────────────────────────────────────────────
        private void DrawFooter(Rect r, AutomationGameComp comp)
        {
            GUI.color = Color.gray;
            Widgets.DrawLineHorizontal(r.x, r.y, r.width);
            GUI.color = Color.white;

            string varsInfo = comp.numericVars.Count > 0
                ? $"  |  Vars: {comp.numericVars.Count}"
                : "";
            string info = $"Rules: {comp.rules.Count}  |  Check: {comp.checkIntervalTicks} ticks  |  " +
                          $"Verbose: {(comp.verboseLogging ? "ON" : "off")}{varsInfo}";
            Widgets.Label(new Rect(r.x + Pad, r.y + 6f, r.width - 210f, r.height), info);

            float addW = 120f;
            if (Widgets.ButtonText(new Rect(r.xMax - addW - Pad, r.y + 4f, addW, 28f), "+ Add Rule"))
                Find.WindowStack.Add(new Dialog_AddEditRule(comp));

            float tmplW = 100f;
            GUI.color = new Color(0.85f, 0.95f, 1f);
            if (Widgets.ButtonText(new Rect(r.xMax - addW - tmplW - Pad * 2f, r.y + 4f, tmplW, 28f), "Templates"))
                Find.WindowStack.Add(new Dialog_RuleTemplates(comp));
            GUI.color = Color.white;

            float ioW = 70f;
            if (Widgets.ButtonText(new Rect(r.xMax - addW - tmplW - ioW - Pad * 3f, r.y + 4f, ioW, 28f), "Export"))
                Find.WindowStack.Add(new Dialog_ImportExport(comp, isExport: true));
            if (Widgets.ButtonText(new Rect(r.xMax - addW - tmplW - ioW * 2f - Pad * 4f, r.y + 4f, ioW, 28f), "Import"))
                Find.WindowStack.Add(new Dialog_ImportExport(comp, isExport: false));

            float settW = 80f;
            if (Widgets.ButtonText(new Rect(r.xMax - addW - tmplW - ioW * 2f - settW - Pad * 5f, r.y + 4f, settW, 28f), "Settings"))
                Find.WindowStack.Add(new Dialog_AutomationSettings(comp));
        }
    }
}
