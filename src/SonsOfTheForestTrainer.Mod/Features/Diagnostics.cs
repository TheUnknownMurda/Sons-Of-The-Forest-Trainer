using System;
using System.Collections.Generic;
using SonsOfTheForestTrainer.Core;
using Sons.Ai.Vail;
using Sons.Atmosphere;
using Sons.Crafting.Structures;
using Sons.Settings;
using Sons.Weapon;
using TheForest.Items.Special;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    /// <summary>Relève les vraies valeurs du jeu : sert aux tests et au rapport de dépannage.</summary>
    public static class Diagnostics
    {
        public static void Register()
        {
            Reg.Act("diag", _ => Read(), menu: true);
#if DEV
            Reg.Act("diag.shot", a => { ScreenCapture.CaptureScreenshot(a.Str("path")); return null; }, menu: true);
            Reg.Act("diag.hit", a => { LocalPlayer.Vitals.ApplyDamage(a.Num("v", 20)); return new { hp = LocalPlayer.Vitals.GetHealth() }; });
            Reg.Act("diag.ammo", a =>
            {
                var w = LocalPlayer.Inventory.RightHandItem?.ItemObject?.GetComponentInChildren<RangedWeapon>(true);
                if (w == null) throw new UserError("Aucune arme à distance en main.");
                w.GetAmmo().Remove(a.Int("n", 3));
                return new { left = w.GetAmmo().GetRemainingAmmo(), cap = w.GetAmmo().GetCapacity() };
            });
            Reg.Act("diag.perf", _ =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var layers = Pickups.Layers(); var t1 = sw.Elapsed.TotalMilliseconds; sw.Restart();
                var a = Pickups.Near(Game.Pos, 5f).Count; var t2 = sw.Elapsed.TotalMilliseconds; sw.Restart();
                var b = Pickups.Near(Game.Pos, 60f).Count; var t3 = sw.Elapsed.TotalMilliseconds; sw.Restart();
                var c = Pickups.Near(Game.Pos, 150f).Count; var t4 = sw.Elapsed.TotalMilliseconds; sw.Restart();
                var fires = 0; var l = Sons.Gameplay.Cooking.CookingSaveManager._cookingSurfaces;
                if (l != null) for (var i = 0; i < l.Count; i++) if (l[i] != null && l[i].GetComponentInParent<Construction.CookingFireNew>() != null) fires++;
                var t5 = sw.Elapsed.TotalMilliseconds; sw.Restart();
                Reg.TickAll(); var t6 = sw.Elapsed.TotalMilliseconds;
                return new { layers, t1, near5 = a, t2, near60 = b, t3, near150 = c, t4, fires, t5, tickAll = t6 };
            });
            Reg.Act("diag.tick", _ =>
            {
                // Coût de chaque option active, la plus lente d'abord.
                var l = new List<(double, string)>();
                foreach (var f in Reg.Features.Values)
                {
                    if (!f.Active) continue;
                    var iv = f is Toggle t ? t.Interval : f is Slider sl ? sl.Interval : 0;
                    if (f is Toggle t2) { t2.Interval = 0; }
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    Reg.Guard(f, f.Tick);
                    l.Add((sw.Elapsed.TotalMilliseconds, f.Id));
                    if (f is Toggle t3) t3.Interval = iv;
                }
                l.Sort((x, y) => y.Item1.CompareTo(x.Item1));
                var r = new List<string>();
                foreach (var e in l) r.Add(e.Item2 + " " + e.Item1.ToString("0.00"));
                return r;
            });
            Reg.Act("diag.knock", _ => { TheForest.DebugConsole.KnockDownLocalPlayer(10); return null; });
            Reg.Act("diag.mid", _ => new { knocked = LocalPlayer.AnimControl.IsMidKnockdown() });
            Reg.Act("diag.consume", a => { SonsSdk.SdkEvents.OnItemConsumed.Invoke(LocalPlayer.Inventory.GetItemInstanceOfType(a.Int("id"))); return new { n = LocalPlayer.Inventory.AmountOf(a.Int("id")) }; });
#endif
        }

        private static Dictionary<string, object> Read()
        {
            var d = new Dictionary<string, object>();
            void P(string k, Func<object> f) { try { d[k] = f(); } catch (Exception e) { d[k] = "!" + e.Message; } }
            P("version", () => TrainerMod.Version);
            P("jeu", () => Application.version);
            P("scene", () => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            P("inWorld", () => Game.InWorld);
            var errs = new Dictionary<string, string>();
            foreach (var f in Reg.Features.Values) if (f.LastError != null) errs[f.Id] = f.LastError;
            d["erreurs"] = errs;
            if (!Game.InWorld) return d;
            var fp = LocalPlayer.FpCharacter;
            P("god", () => Cheats.GodModeEnabled);
            P("energy", () => Cheats.InfiniteEnergyEnabled);
            P("oneHitTree", () => Cheats.OneHitTreeCuttingEnabled);
            P("hp", () => LocalPlayer.Vitals.GetHealth() + "/" + LocalPlayer.Vitals.GetMaxHealth());
            P("walk", () => fp._walkSpeed); P("run", () => fp._runSpeed); P("swim", () => fp._swimSpeed);
            P("jump", () => fp._jumpHeight); P("gravity", () => fp.gravity); P("grounded", () => fp.Grounded);
            P("fallDmg", () => fp._baseFallDamage); P("fpcEnabled", () => fp.enabled);
            P("kinematic", () => LocalPlayer.Rigidbody.isKinematic);
            P("body", () => LocalPlayer.Stats._bodyTemperature + " froid<" + LocalPlayer.Stats._coldAtTemperature + " gel<" + LocalPlayer.Stats._freezeAtTemperature);
            P("cold", () => LocalPlayer.Vitals.IsCold);
            P("ghost", () => VailActorManager.GhostPlayer);
            P("timeScale", () => Time.timeScale);
            P("heldItem", () => LocalPlayer.Inventory.RightHandItem?.Data?.Name);
            P("ammo", () => { var w = Weapons.HeldWeapon(); return w == null ? null : w.GetAmmo().GetRemainingAmmo() + "/" + w.GetAmmo().GetCapacity(); });
            P("fireDelay", () => LocalPlayer.Inventory.RightHandItem?.ItemObject?.GetComponentInChildren<RangedWeaponController>(true)?._fireDelay);
            P("axeDmg", () => Sons.Items.Core.ItemDatabaseManager.ItemById(379).MeleeWeaponData.Damage);
            P("axeSwing", () => Sons.Items.Core.ItemDatabaseManager.ItemById(379).MeleeWeaponData.SwingSpeed);
            P("bulletDmg", () => Sons.Items.Core.ItemDatabaseManager.ItemById(362).Ammo.ProjectileInfo.muzzleDamage);
            P("rope", () => Sons.Items.Core.ItemDatabaseManager.ItemById(403).MaxAmount + " / place " + LocalPlayer.Inventory.GetMaxAmountOf(403));
            P("instantBuild", () => StructureCraftingSystem._instance.InstantBuild);
            P("infMaterials", () => StructureCraftingSystem._instance.InfiniteItemHack);
            P("noCuttings", () => StructureCraftingSystem._instance.BlockCuttingsSpawn);
            P("infLogs", () => LocalPlayer.Transform.GetComponentInChildren<HeldOnlyItemController>(true)?.InfiniteHack);
            P("cm", () => SonsSdk.GameState.ConstructionManager != null);
            P("aiPaused", () => Ai.Sim().IsPaused); P("aiDisabled", () => Ai.Sim().IsDisabled);
            P("aiSpeed", () => VailActorManager.DebugAnimSpeed);
            P("anger", () => Ai.Sim().GetCannibalAngerLevel());
            P("actors", () => VailActorManager._instance._activeActors.Count);
            P("world", () => Ai.Sim().GetAllActors().Length);
            P("rain", () => WeatherSystem.Instance._currentRainType.ToString() + " dé " + WeatherSystem.Instance.RainDiceRoll);
            P("season", () => SeasonsManager.ActiveSeason.ToString());
            P("wind", () => WeatherSystem.Instance._windIntensity);
            P("fov", () => Game.Cam.fieldOfView);
            P("grass", () => AdvancedTerrainGrass.GrassManager._instance?.DoRenderGrass);
            P("hour", () => WorldFx.CurrentHour());
            P("armorLevel", () => Ai.Sim().GetCannibalArmorLevel());
            P("kelvin", () => Ai.Sim().FindRobbyActor() != null);
            P("strength", () => LocalPlayer.Vitals.CurrentStrengthLevel);
            P("pos", () => Game.Pos.ToString());
            P("timeSpeed", () => Sons.Environment.TimeOfDayHolder.GetBaseSpeedMultiplier());
            P("runInBackground", () => Application.runInBackground);
            P("fullscreen", () => Screen.fullScreenMode.ToString() + " " + Screen.width + "x" + Screen.height);
            P("kv", () => { var a = Sheets.Of<Sons.Gameplay.KnightVControlDefinition>(); return a.Count == 0 ? null : a[0].MaxVelocity + " saut " + a[0].JumpForce; });
            P("cart", () => { var a = Sheets.Of<Sons.Gameplay.GolfCartControllerDefinition>(); return a.Count == 0 ? null : (object)a[0].TorqueCurveMultiplier; });
            P("glider", () => { var a = Sheets.Of<Sons.Gameplay.HangGliderSettings>(); return a.Count == 0 ? null : (object)a[0].ConstantForwardForce; });
            P("flash", () => LocalPlayer.Inventory.LeftHandItem?.ItemObject?.GetComponentInChildren<FlashlightController>(true)?._remainingPower);
            P("cam", () => Game.Cam.transform.position.ToString());
            P("camName", () => Game.Cam.name);
            P("skipAnims", () => SonsSdk.GameState.ConstructionManager?.SkipPlaceAnimations?.Setting);
            P("sled", () => { var a = Sheets.Of<Sons.Gameplay.LogSledControllerDefinition>(); return a.Count == 0 ? null : a[0].InputMoveSpeed + " plein " + a[0].StorageFullMoveSpeedMultiplier; });
            P("zips", () => { var z = Sons.Gameplay.ZipLines.ZipLineManager._instance?._ziplines; return z == null || z.Count == 0 ? "0" : z.Count + " v " + z[0]._maxVelocity; });
            P("craft", () => { var c = Sons.Crafting.CraftingSystem.Instance ?? SonsSdk.GameState.CraftingSystem; return c == null ? null : c._consecutiveItemCraftingSpeedIncrease + " max " + c._maxConsecutiveItemCraftingSpeed + " n " + c._consecutiveCraftsOfTheSameItem; });
            P("volumes", () => Visuals.FogState());
            P("lamp", () => Visuals.LampState());
            P("blockDeath", () => PlayerStats._blockFinalDeath); P("respawnHere", () => LocalPlayer.Stats._debugInstantRespawn);
            P("cone", () => Sons.Items.Core.ItemDatabaseManager.ItemById(364).Ammo.ScatterShotConeAngleDegrees);
            P("bulletSpeed", () => Sons.Items.Core.ItemDatabaseManager.ItemById(362).Ammo.ProjectileInfo.maxSpeed);
            P("build", () => "feux " + Sons.Gameplay.Cooking.CookingSaveManager._cookingSurfaces?.Count + " potagers " + Sons.Gameplay.Gardening.GardenPlotSaveManager._gardenPlots?.Count + " eau " + Sons.Gameplay.RainCatcherSaveManager._rainCatchers?.Count + " plans finis " + ScrewStructureManager._instance?._structures?.Count);
            P("sticks", () => LocalPlayer.Inventory.AmountOf(392));
            P("raft", () => { var a = Sheets.Of<Sons.Gameplay.RaftControllerDefinition>(); return a.Count == 0 ? null : (object)a[0].ForwardForce; });
            return d;
        }
    }
}
