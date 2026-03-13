using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.UI
{
    /// <summary>
    /// Import/Export dialog for sharing automation rules.
    /// Export: shows XML text that can be copied.
    /// Import: accepts pasted XML text and adds rules.
    /// </summary>
    public class Dialog_ImportExport : Window
    {
        private readonly AutomationGameComp comp;
        private readonly bool isExport;
        private string textBuffer = "";

        public override Vector2 InitialSize => new Vector2(600f, 450f);

        public Dialog_ImportExport(AutomationGameComp comp, bool isExport)
        {
            this.comp = comp;
            this.isExport = isExport;
            doCloseButton = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;

            if (isExport)
            {
                var enabledRules = comp.rules.FindAll(r => r.enabled);
                textBuffer = RuleSerializer.ExportRules(enabledRules.Count > 0 ? enabledRules : comp.rules);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            string title = isExport ? "Export Rules" : "Import Rules";
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f), title);
            Text.Font = GameFont.Small;

            if (isExport)
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 20f),
                    "Copy the XML below and share it. Use Import to add rules from shared XML.");
                GUI.color = Color.white;
            }
            else
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 20f),
                    "Paste exported rule XML below, then click Import.");
                GUI.color = Color.white;
            }

            Rect textArea = new Rect(inRect.x, inRect.y + 58f, inRect.width, inRect.height - 140f);
            textBuffer = Widgets.TextArea(textArea, textBuffer);

            if (!isExport)
            {
                Rect importBtn = new Rect(inRect.x + inRect.width - 200f, inRect.yMax - 70f, 190f, 32f);
                GUI.color = new Color(0.5f, 1f, 0.6f);
                if (Widgets.ButtonText(importBtn, "Import Rules"))
                {
                    List<AutomationRule> imported = RuleSerializer.ImportRules(textBuffer);
                    if (imported.Count > 0)
                    {
                        foreach (var rule in imported)
                            comp.rules.Add(rule);

                        Messages.Message(
                            $"[IFTTT] Imported {imported.Count} rule(s).",
                            MessageTypeDefOf.PositiveEvent, historical: false);
                        Close();
                    }
                    else
                    {
                        Messages.Message(
                            "[IFTTT] No valid rules found in the pasted XML.",
                            MessageTypeDefOf.RejectInput, historical: false);
                    }
                }
                GUI.color = Color.white;
            }
            else
            {
                // Copy all button
                Rect copyBtn = new Rect(inRect.x + inRect.width - 200f, inRect.yMax - 70f, 190f, 32f);
                if (Widgets.ButtonText(copyBtn, "Copy to Clipboard"))
                {
                    GUIUtility.systemCopyBuffer = textBuffer;
                    Messages.Message(
                        "[IFTTT] Rules XML copied to clipboard.",
                        MessageTypeDefOf.PositiveEvent, historical: false);
                }

                // Export only selected category
                Rect selBtn = new Rect(inRect.x, inRect.yMax - 70f, 190f, 32f);
                if (Widgets.ButtonText(selBtn, "Export All Rules"))
                {
                    textBuffer = RuleSerializer.ExportRules(comp.rules);
                }
            }
        }
    }
}
