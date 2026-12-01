#if DEV
using System;
using System.Collections.Generic;
using Construction;
using SonsOfTheForestTrainer.Core;
using Sons.Crafting.Structures;
using Sons.Gameplay;
using Sons.Gameplay.Cooking;
using Sons.Gameplay.Gardening;
using Sons.Gameplay.ZipLines;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    /// <summary>Actions réservées aux essais (build.ps1 -Dev) : posent un campement pour observer les options.</summary>
    public static class DevTests
    {
        public static void Register()
        {
            Reg.Act("dev.recipes", _ =>
            {
                var r = new List<string>();
                var l = ScrewStructureManager._instance._database._recipes;
                for (var i = 0; i < l.Count; i++) if (l[i] != null) r.Add(l[i]._id + ":" + l[i]._displayName);
                return r;
            });
            Reg.Act("dev.place", a =>
            {
                var l = ScrewStructureManager._instance._database._recipes;
                StructureRecipe rec = null;
                for (var i = 0; i < l.Count; i++) if (l[i] != null && l[i]._id == a.Int("id")) rec = l[i];
                if (rec == null) throw new UserError("Recette inconnue");
                var p = Game.InFront(a.Num("d", 4), 0);
                p += LocalPlayer.Transform.right * a.Num("side", 0);
                p.y = Game.Ground(p.x, p.z, p.y);
                StructureCraftingSystem._instance.PlaceStructureNode(rec, p, Quaternion.identity, true, null, true, false, null);
                return rec._displayName;
            });
            Reg.Act("dev.camp", _ => Camp());
            Reg.Act("dev.plant", _ =>
            {
                var n = 0; var l = GardenPlotSaveManager._gardenPlots;
                for (var i = 0; l != null && i < l.Count; i++)
                {
                    var g = l[i];
                    if (g == null || g._isGrowing || g._validPlantData == null || g._validPlantData.Count == 0) continue;
                    g.PlantSeedId(g._validPlantData[0]._seedItemId);
                    n++;
                }
                return n;
            });
            Reg.Act("dev.meat", _ =>
            {
                LocalPlayer.Inventory.AddItem(433, 3, true);
                var all = ScrewStructureManager._instance._structures; var ok = 0;
                for (var i = 0; i < all.Count; i++)
                {
                    var rack = all[i]?.TryCast<DryingRackScrewStructure>();
                    if (rack != null && rack.TryAddItem(LocalPlayer.Inventory.GetItemInstanceOfType(433))) ok++;
                }
                return ok;
            });
            Reg.Act("dev.fire", a =>
            {
                var n = 0; var l = CookingSaveManager._cookingSurfaces;
                for (var i = 0; l != null && i < l.Count; i++)
                {
                    var f = Building.FireOf(l[i]);
                    if (f == null || Vector3.Distance(f.transform.position, Game.Pos) > 25f) continue;
                    f.SetLitStatus(true);
                    f._fuel.Amount = a.Num("fuel", 3);
                    n++;
                }
                return n;
            });
            Reg.Act("dev.zip", _ =>
            {
                var p = Game.Pos + Vector3.up * 8f;
                ZipLineManager._instance.CreateZipLine(p, p + LocalPlayer.Transform.forward * 25f - Vector3.up * 4f, true, null, null);
                return ZipLineManager._instance._ziplines.Count;
            });
            Reg.Act("dev.struct", _ =>
            {
                // Sans protection, l'appel à vide plante dans le jeu ; intercepté, il ne fait rien.
                try { StructureDestructionManager._instance.DamageInternal(null, null, null); return "fonction sautée"; }
                catch (Exception e) { return "fonction exécutée (" + e.GetType().Name + ")"; }
            });
            Reg.Act("dev.craft", _ =>
            {
                var c = Sons.Crafting.CraftingSystem.Instance ?? SonsSdk.GameState.CraftingSystem;
                try { c.ConsumeIngredientsForRecipe(null); return "fonction sautée"; }
                catch (Exception e) { return "fonction exécutée (" + e.GetType().Name + ")"; }
            });
        }

        private static object Camp()
        {
            var d = new Dictionary<string, object>();
            var water = new List<string>(); var rc = RainCatcherSaveManager._rainCatchers;
            for (var i = 0; rc != null && i < rc.Count; i++) if (rc[i] != null) water.Add($"{rc[i]._currentVolume:0.0}/{rc[i]._maxVolume:0.0}{(rc[i]._isFrozen ? " gelé" : "")}");
            d["eau"] = water;
            var plots = new List<string>(); var gp = GardenPlotSaveManager._gardenPlots;
            for (var i = 0; gp != null && i < gp.Count; i++) if (gp[i] != null) plots.Add($"pousse {gp[i]._isGrowing} reste {gp[i]._growTimeSecondsRemaining:0} mûr {gp[i]._grownPlant != null}");
            d["potagers"] = plots;
            var dry = new List<string>(); var all = ScrewStructureManager._instance._structures;
            for (var i = 0; i < all.Count; i++)
            {
                var rack = all[i]?.TryCast<DryingRackScrewStructure>();
                if (rack == null || rack._hookPoints == null) continue;
                for (var k = 0; k < rack._hookPoints.Count; k++) dry.Add(rack._hookPoints[k]._remainingCureTimeSeconds.ToString("0"));
            }
            d["séchoirs"] = dry;
            var fires = new List<string>(); var cs = CookingSaveManager._cookingSurfaces;
            for (var i = 0; cs != null && i < cs.Count; i++)
            {
                var f = cs[i] == null ? null : Building.FireOf(cs[i]);
                if (f != null && Vector3.Distance(f.transform.position, Game.Pos) < 25f) fires.Add($"{(f.IsLit ? "allumé" : "éteint")} {f._fuel.Amount:0.0}/{f._fuel.MaxAmount:0.0}");
            }
            d["feux proches"] = fires;
            var z = ZipLineManager._instance?._ziplines;
            d["tyroliennes"] = z == null || z.Count == 0 ? "0" : z.Count + " v " + z[0]._maxVelocity;
            return d;
        }
    }
}
#endif
