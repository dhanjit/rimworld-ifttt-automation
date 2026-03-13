using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Orders filtered pawns to equip a specific weapon type from the map.
    /// Dispatches walk-to-and-equip jobs; prevents double-claiming items.
    /// </summary>
    public class Action_EquipWeapon : AutomationAction
    {
        public PawnKindFilter pawnKind = PawnKindFilter.Colonist;
        public string weaponDefName = "";
        public bool onlyUnarmed = true; // only equip pawns that have no weapon

        public override string Label => "Equip weapon";

        public override string Description
        {
            get
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(weaponDefName);
                string name = d != null ? d.label.CapitalizeFirst() : (weaponDefName.NullOrEmpty() ? "?" : weaponDefName);
                return $"Equip {pawnKind.ToString().ToLower()} with {name}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 130f;

        public override bool Execute(Map map)
        {
            ThingDef weaponDef = DefDatabase<ThingDef>.GetNamedSilentFail(weaponDefName);
            if (weaponDef == null) return false;

            var pawns = PawnFilterHelper.GetPawns(map, pawnKind, "", "")
                .Where(p => !p.Dead && p.Spawned && !p.Downed && !p.InMentalState
                         && p.equipment != null
                         && (!onlyUnarmed || p.equipment.Primary == null))
                .ToList();

            if (pawns.Count == 0) return false;

            var weapons = map.listerThings.ThingsOfDef(weaponDef)
                .Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer))
                .ToList();

            var usedWeapons = new HashSet<Thing>();
            int equipped = 0;

            foreach (Pawn pawn in pawns)
            {
                // Skip if already being equipped by job
                if (pawn.CurJobDef == JobDefOf.Equip) continue;

                Thing weapon = weapons.FirstOrDefault(w => !usedWeapons.Contains(w)
                    && pawn.CanReserveAndReach(w, PathEndMode.ClosestTouch, Danger.Deadly));
                if (weapon == null) continue;

                Job job = JobMaker.MakeJob(JobDefOf.Equip, weapon);
                pawn.jobs.TryTakeOrderedJob(job);
                usedWeapons.Add(weapon);
                equipped++;
            }

            return equipped > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            PawnFilterHelper.DrawKindFilter(pawnKind, v => pawnKind = v, listing);

            listing.Label("Weapon type:");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(weaponDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (weaponDefName.NullOrEmpty() ? "(select)" : weaponDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.IsWeapon && !d.label.NullOrEmpty() && d.PlayerAcquirable)
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => weaponDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            listing.CheckboxLabeled("Only unarmed pawns", ref onlyUnarmed);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnKind, "pawnKind", PawnKindFilter.Colonist);
            Scribe_Values.Look(ref weaponDefName, "weaponDefName", "");
            Scribe_Values.Look(ref onlyUnarmed, "onlyUnarmed", true);
        }
    }
}
