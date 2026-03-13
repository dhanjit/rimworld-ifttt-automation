using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldIFTTT.Actions
{
    /// <summary>
    /// Toggles fire-at-will (hold fire) for turrets and pawns.
    /// Useful for: power saving (disable turrets at peace), defensive posture management.
    /// </summary>
    public class Action_FireAtWill : AutomationAction
    {
        public bool enableFiring = true;
        public string turretDefName = ""; // empty = all turrets

        public override string Label => "Set fire at will";

        public override string Description
        {
            get
            {
                string target = turretDefName.NullOrEmpty() ? "all turrets" : turretDefName;
                return enableFiring ? $"Enable firing on {target}" : $"Hold fire on {target}";
            }
        }

        public override bool HasConfig => true;
        public override float ConfigHeight => 100f;

        public override bool Execute(Map map)
        {
            ThingDef turretDef = turretDefName.NullOrEmpty()
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(turretDefName);

            var turrets = map.listerBuildings.allBuildingsColonist
                .Where(b =>
                {
                    if (turretDef != null && b.def != turretDef) return false;
                    return b is Building_Turret;
                })
                .Cast<Building_Turret>()
                .ToList();

            if (turrets.Count == 0) return false;

            int changed = 0;
            foreach (Building_Turret turret in turrets)
            {
                // Use reflection to access holdFire field (protected in Building_TurretGun)
                var field = turret.GetType().GetField("holdFire",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    bool holding = (bool)field.GetValue(turret);
                    bool desiredHold = !enableFiring;
                    if (holding != desiredHold)
                    {
                        field.SetValue(turret, desiredHold);
                        changed++;
                    }
                }
            }

            return changed > 0;
        }

        public override void DrawConfig(Listing_Standard listing)
        {
            listing.Label("Turret type (empty = all):");
            ThingDef cur = DefDatabase<ThingDef>.GetNamedSilentFail(turretDefName);
            string btn = cur != null ? cur.label.CapitalizeFirst()
                : (turretDefName.NullOrEmpty() ? "(all turrets)" : turretDefName);

            if (Widgets.ButtonText(listing.GetRect(24f), btn))
            {
                var opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("(all turrets)", () => turretDefName = ""));
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.building != null && d.building.IsTurret && !d.label.NullOrEmpty())
                    .OrderBy(d => d.label))
                {
                    string dn = d.defName;
                    opts.Add(new FloatMenuOption(d.label.CapitalizeFirst(), () => turretDefName = dn));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Rect row = listing.GetRect(24f);
            float w = row.width / 2f;
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x, row.y, w, 24f), "Fire at will",
                enableFiring, () => enableFiring = true);
            PawnFilterHelper.DrawToggleBtn(
                new Rect(row.x + w, row.y, w, 24f), "Hold fire",
                !enableFiring, () => enableFiring = false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableFiring, "enableFiring", true);
            Scribe_Values.Look(ref turretDefName, "turretDefName", "");
        }
    }
}
