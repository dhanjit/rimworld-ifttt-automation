using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Assigns a drug policy to filtered pawns.
    /// </summary>
    public class Action_SetDrugPolicy : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string policyLabel = "";

        public override string Label => "Set drug policy";

        public override string Description
        {
            get
            {
                string kind = pawnKind.ToString().ToLower();
                string pol = policyLabel.NullOrEmpty() ? "?" : policyLabel;
                return $"Set {kind} drug policy → '{pol}'";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            if (policyLabel.NullOrEmpty()) return false;

            DrugPolicy policy = Current.Game.drugPolicyDatabase.AllPolicies
                .FirstOrDefault(p => p.label == policyLabel);
            if (policy == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && p.drugs != null)
                .ToList();

            if (pawns.Count == 0) return false;

            foreach (Pawn pawn in pawns)
                pawn.drugs.CurrentPolicy = policy;

            return true;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Drug policy:");
            string btn = policyLabel.NullOrEmpty() ? "(select)" : policyLabel;
            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                if (Current.Game?.drugPolicyDatabase != null)
                {
                    foreach (var p in Current.Game.drugPolicyDatabase.AllPolicies)
                    {
                        string lbl = p.label;
                        opts.Add(new FloatMenuOption(lbl, () => policyLabel = lbl));
                    }
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref policyLabel, "policyLabel", "");
        }
    }
}
