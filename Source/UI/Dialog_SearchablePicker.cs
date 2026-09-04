using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.UI
{
    /// <summary>
    /// A searchable picker dialog that replaces FloatMenu for long lists (triggers/actions).
    /// Groups items by category with a text filter at the top.
    /// </summary>
    public class Dialog_SearchablePicker : Window
    {
        public override Vector2 InitialSize => new Vector2(420f, 520f);

        private readonly string title;
        private readonly List<PickerEntry> allEntries;
        private readonly List<PickerEntry> filtered = new List<PickerEntry>();
        private string searchText = "";
        private Vector2 scrollPos;

        private const float RowH = 28f;
        private const float SearchH = 30f;
        private const float SepH = 22f;

        public Dialog_SearchablePicker(string title, List<PickerEntry> entries)
        {
            this.title = title;
            this.allEntries = entries;
            RebuildFiltered();

            doCloseButton = false;
            absorbInputAroundWindow = true;
            closeOnAccept = false;
            closeOnCancel = true;
            draggable = true;
        }

        private void RebuildFiltered()
        {
            filtered.Clear();
            string lowerSearch = searchText.ToLowerInvariant().Trim();
            string lastCat = null;

            for (int i = 0; i < allEntries.Count; i++)
            {
                PickerEntry e = allEntries[i];

                // If searching, skip category separators and filter by label
                if (!string.IsNullOrEmpty(lowerSearch))
                {
                    if (e.isSeparator) continue;
                    if (!e.label.ToLowerInvariant().Contains(lowerSearch)) continue;

                    // Insert category header if it changed
                    if (e.category != lastCat)
                    {
                        filtered.Add(new PickerEntry { label = e.category, isSeparator = true });
                        lastCat = e.category;
                    }
                    filtered.Add(e);
                }
                else
                {
                    filtered.Add(e);
                }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            // Title
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0, 0, inRect.width - 80f, 32f), title);
            Text.Font = GameFont.Small;

            // Close button
            if (Widgets.ButtonText(new Rect(inRect.width - 70f, 2f, 66f, 26f), "Cancel"))
                Close();

            // Search bar
            float y = 36f;
            GUI.SetNextControlName("SearchField");
            string newSearch = Widgets.TextField(new Rect(0, y, inRect.width, SearchH), searchText);
            if (newSearch != searchText)
            {
                searchText = newSearch;
                RebuildFiltered();
            }
            y += SearchH + 4f;

            // Focus search field on open
            if (Event.current.type == EventType.Layout)
                GUI.FocusControl("SearchField");

            // Item count
            int itemCount = 0;
            for (int i = 0; i < filtered.Count; i++)
                if (!filtered[i].isSeparator) itemCount++;

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0, y, inRect.width, 16f),
                $"{itemCount} items" + (string.IsNullOrEmpty(searchText) ? "" : $" matching \"{searchText}\""));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 18f;

            // Scrollable list
            Rect scrollArea = new Rect(0, y, inRect.width, inRect.height - y);
            float totalH = 0f;
            for (int i = 0; i < filtered.Count; i++)
                totalH += filtered[i].isSeparator ? SepH : RowH;
            Rect viewRect = new Rect(0, 0, scrollArea.width - 20f, totalH);

            Widgets.BeginScrollView(scrollArea, ref scrollPos, viewRect);
            float ry = 0f;
            for (int i = 0; i < filtered.Count; i++)
            {
                PickerEntry entry = filtered[i];
                if (entry.isSeparator)
                {
                    // Category header
                    GUI.color = new Color(0.7f, 0.85f, 1f);
                    Text.Font = GameFont.Tiny;
                    Widgets.Label(new Rect(4f, ry + 4f, viewRect.width, SepH - 4f), $"── {entry.label} ──");
                    Text.Font = GameFont.Small;
                    GUI.color = Color.white;
                    ry += SepH;
                }
                else
                {
                    Rect rowRect = new Rect(0, ry, viewRect.width, RowH);
                    if (i % 2 == 0) Widgets.DrawAltRect(rowRect);

                    if (Mouse.IsOver(rowRect))
                        Widgets.DrawHighlight(rowRect);

                    if (Widgets.ButtonInvisible(rowRect))
                    {
                        entry.onSelect?.Invoke();
                        Close();
                    }

                    Widgets.Label(new Rect(12f, ry + 3f, viewRect.width - 16f, RowH - 6f),
                        entry.label.Truncate(viewRect.width - 20f));
                    ry += RowH;
                }
            }
            Widgets.EndScrollView();
        }

        // ── Builder helpers ──────────────────────────────────────────────────

        /// <summary>
        /// Builds a categorized picker entry list for trigger types.
        /// </summary>
        public static List<PickerEntry> BuildTriggerEntries(Action<Type> onSelect)
        {
            var entries = new List<PickerEntry>();
            var grouped = new List<(string cat, List<Type> types)>();
            var seen = new HashSet<string>();

            for (int i = 0; i < TriggerRegistry.AllTypes.Count; i++)
            {
                Type t = TriggerRegistry.AllTypes[i];
                string cat = TriggerRegistry.GetCategory(t);
                if (!seen.Contains(cat))
                {
                    seen.Add(cat);
                    grouped.Add((cat, new List<Type>()));
                }
                for (int j = 0; j < grouped.Count; j++)
                    if (grouped[j].cat == cat) { grouped[j].types.Add(t); break; }
            }

            for (int g = 0; g < grouped.Count; g++)
            {
                var (cat, types) = grouped[g];
                entries.Add(new PickerEntry { label = cat, isSeparator = true, category = cat });
                for (int t = 0; t < types.Count; t++)
                {
                    Type captured = types[t];
                    entries.Add(new PickerEntry
                    {
                        label = TriggerRegistry.GetLabel(captured),
                        category = cat,
                        onSelect = () => onSelect(captured),
                    });
                }
            }
            return entries;
        }

        /// <summary>
        /// Builds a categorized picker entry list for action types.
        /// </summary>
        public static List<PickerEntry> BuildActionEntries(Action<Type> onSelect)
        {
            var entries = new List<PickerEntry>();
            var grouped = new List<(string cat, List<Type> types)>();
            var seen = new HashSet<string>();

            for (int i = 0; i < ActionRegistry.AllTypes.Count; i++)
            {
                Type t = ActionRegistry.AllTypes[i];
                string cat = ActionRegistry.GetCategory(t);
                if (!seen.Contains(cat))
                {
                    seen.Add(cat);
                    grouped.Add((cat, new List<Type>()));
                }
                for (int j = 0; j < grouped.Count; j++)
                    if (grouped[j].cat == cat) { grouped[j].types.Add(t); break; }
            }

            for (int g = 0; g < grouped.Count; g++)
            {
                var (cat, types) = grouped[g];
                entries.Add(new PickerEntry { label = cat, isSeparator = true, category = cat });
                for (int t = 0; t < types.Count; t++)
                {
                    Type captured = types[t];
                    entries.Add(new PickerEntry
                    {
                        label = ActionRegistry.GetLabel(captured),
                        category = cat,
                        onSelect = () => onSelect(captured),
                    });
                }
            }
            return entries;
        }
    }

    /// <summary>
    /// A single entry in the searchable picker — either a selectable item or a category separator.
    /// </summary>
    public class PickerEntry
    {
        public string label;
        public string category;
        public bool isSeparator;
        public Action onSelect;
    }
}
