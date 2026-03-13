using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.UI
{
    /// <summary>
    /// Template picker dialog — shows pre-built automation rules organized by category.
    /// Users can preview and add templates with one click.
    /// </summary>
    public class Dialog_RuleTemplates : Window
    {
        private readonly AutomationGameComp comp;
        private RuleCategory selectedCategory = RuleCategory.All;
        private Vector2 scrollPos;

        private const float RowH = 60f;
        private const float Pad = 6f;

        public override Vector2 InitialSize => new Vector2(620f, 520f);

        public Dialog_RuleTemplates(AutomationGameComp comp)
        {
            this.comp = comp;
            doCloseButton = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f), "Rule Templates");
            Text.Font = GameFont.Small;

            // Category tabs
            float tabY = inRect.y + 34f;
            DrawCategoryTabs(new Rect(inRect.x, tabY, inRect.width, 26f));

            // Template list
            float listY = tabY + 30f;
            float listH = inRect.height - listY - 50f; // leave room for close button
            Rect listRect = new Rect(inRect.x, listY, inRect.width, listH);

            var templates = RuleTemplateLibrary.AllTemplates
                .Where(t => selectedCategory == RuleCategory.All || t.Category == selectedCategory)
                .ToList();

            Rect viewContent = new Rect(0, 0, listRect.width - 20f, templates.Count * RowH);
            Widgets.BeginScrollView(listRect, ref scrollPos, viewContent);

            for (int i = 0; i < templates.Count; i++)
            {
                Rect row = new Rect(0, i * RowH, viewContent.width, RowH);
                if (i % 2 == 0) Widgets.DrawAltRect(row);
                DrawTemplateRow(row, templates[i]);
            }

            Widgets.EndScrollView();
        }

        private static readonly RuleCategory[] TabOrder =
        {
            RuleCategory.All, RuleCategory.Combat, RuleCategory.ColonyManagement,
            RuleCategory.Economy, RuleCategory.Social, RuleCategory.Medical,
            RuleCategory.Research, RuleCategory.Notifications,
        };

        private void DrawCategoryTabs(Rect r)
        {
            float tabW = r.width / TabOrder.Length;
            for (int i = 0; i < TabOrder.Length; i++)
            {
                RuleCategory cat = TabOrder[i];
                int count = cat == RuleCategory.All
                    ? RuleTemplateLibrary.AllTemplates.Count
                    : RuleTemplateLibrary.AllTemplates.Count(t => t.Category == cat);

                Rect tabR = new Rect(r.x + tabW * i, r.y, tabW - 2f, r.height);
                if (cat == selectedCategory) GUI.color = new Color(0.6f, 0.85f, 1f);
                string label = cat == RuleCategory.All ? "All" :
                    cat == RuleCategory.ColonyManagement ? "Colony" :
                    cat == RuleCategory.Notifications ? "Alerts" : cat.ToString();
                if (Widgets.ButtonText(tabR, $"{label} ({count})"))
                    selectedCategory = cat;
                GUI.color = Color.white;
            }
        }

        private void DrawTemplateRow(Rect row, RuleTemplate template)
        {
            // Name (bold)
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.9f, 0.95f, 1f);
            Widgets.Label(new Rect(row.x + Pad, row.y + 4f, row.width - 110f, 22f), template.Name);
            GUI.color = Color.white;

            // Category badge
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.6f, 0.8f, 0.6f);
            Widgets.Label(new Rect(row.x + Pad, row.y + 22f, 80f, 16f), template.Category.ToString());
            GUI.color = Color.white;

            // Description
            GUI.color = Color.gray;
            Widgets.Label(new Rect(row.x + Pad + 85f, row.y + 22f, row.width - 200f, 32f),
                template.Description.Truncate(row.width - 200f));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            // Add button
            GUI.color = new Color(0.5f, 1f, 0.6f);
            if (Widgets.ButtonText(new Rect(row.xMax - 100f, row.y + (RowH - 28f) / 2f, 90f, 28f), "+ Add"))
            {
                AutomationRule rule = template.CreateRule();
                comp.rules.Add(rule);

                Messages.Message(
                    $"[IFTTT] Added rule template: {template.Name}",
                    MessageTypeDefOf.PositiveEvent, historical: false);
            }
            GUI.color = Color.white;
        }
    }
}
