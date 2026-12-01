using System;
using System.Collections.Generic;
using Construction;
using SonsOfTheForestTrainer.Core;
using Sons.Atmosphere;
using Sons.Crafting.Structures;
using Sons.Environment;
using Sons.Gameplay;
using Sons.Gameplay.Cooking;
using Sons.Gameplay.Gardening;
using Sons.Gameplay.GameSetup;
using Sons.Save;
using TheForest.Items.Special;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Building
    {
        private static HeldOnlyItemController Held()
            => LocalPlayer.Transform == null ? null : LocalPlayer.Transform.GetComponentInChildren<HeldOnlyItemController>(true);

        private static ConstructionManager Cm() => SonsSdk.GameState.ConstructionManager;

        private static StructureCraftingSystem Scs()
        {
            var s = StructureCraftingSystem._instance;
            if (s == null) throw new UserError("Le système de construction n'est pas encore chargé.");
            return s;
        }

        public static void Register()
        {
            // ── Matériaux et chantier ───────────────────────────────
            Reg.Toggle("infLogs", on => Held()?.SetInfiniteItemsHackSetting(on), () =>
            {
                var h = Held();
                if (h != null && !h.InfiniteHack) h.SetInfiniteItemsHackSetting(true);
            }, 2f);
            Reg.Toggle("infMaterials", on => Scs().SetInfiniteItemHack(on));
            Reg.Toggle("fullLoad", on => Held()?.SetPlaceFullLoadHackSetting(on));
            Reg.Toggle("noCuttings", on =>
            {
                Scs().SetBlockCuttingsSpawn(on);
                Cm()?.SetSkipCuttingsSpawn(on);
            });
            Reg.Toggle("instantBuild", on => Scs().InstantBookBuildInternal(on));
            Reg.Toggle("skipAnims", on =>
            {
                var d = Cm()?.SkipPlaceAnimations;
                if (d == null) return;
                var b = Base.Of("skipAnims", () => d.Setting ? 1 : 0) > 0.5f;
                d.Setting = on || b;
            });
            Reg.Toggle("buildCaves", on => Cm()?.SetAllowFreeFormInCaves(on));
            Reg.Toggle("creative", on => GameSetupManager.SetCreativeModeSetting(on));

            Reg.Act("finishBlueprints", a => Blueprints(a.Num("radius", 100), n => n.StructureCompleted(false)));
            Reg.Act("cancelBlueprints", a => Blueprints(a.Num("radius", 100), n => n.CancelStructure()));
            Reg.Act("repair", a =>
            {
                var n = 0;
                for (var i = 0; i < 400; i++)
                {
                    if (!StructureDestructionManager.TryGetStructureToRepair(Game.Pos, a.Num("radius", 30), out var s) || s == null) break;
                    if (!StructureDestructionManager.TryRepair(s, out var done)) break;
                    if (done) n++;
                }
                return new { count = n };
            });

            // ── Campement ───────────────────────────────────────────
            Reg.Toggle("fires", tick: () =>
            {
                foreach (var s in List(CookingSaveManager._cookingSurfaces))
                {
                    var f = FireOf(s);
                    if (f == null || !f.IsLit || f._fuel == null) continue;
                    var max = f._fuel.MaxAmount;
                    if (f._fuel.Amount < max * 0.9f) f._fuel.Amount = max;
                }
            }, interval: 4f);
            Reg.Toggle("fastCook", tick: () =>
            {
                foreach (var s in List(CookingSaveManager._cookingSurfaces))
                {
                    foreach (var h in List(s._cookingSurfaceHookPoints))
                    {
                        if (!h._pickupItemAssigned) continue;
                        if (h._cookTimeRemaining > 0.2f) h._cookTimeRemaining = 0.1f;
                        // Cuit d'un coup, mais ne brûle plus.
                        if (h.IsCooked && h._burntTimeRemaining < 60f) h._burntTimeRemaining = 600f;
                    }
                    var pot = s._cookingPot;
                    if (pot != null && pot._cookTimeRemaining > 0.2f) pot._cookTimeRemaining = 0.1f;
                }
            }, interval: 1f);
            Reg.Toggle("fastDry", tick: () =>
            {
                var all = ScrewStructureManager._instance?._structures;
                if (all == null) return;
                for (var i = 0; i < all.Count; i++)
                {
                    var rack = all[i]?.TryCast<DryingRackScrewStructure>();
                    if (rack == null) continue;
                    foreach (var h in List(rack._hookPoints))
                        if (h._remainingCureTimeSeconds > 1f) h._remainingCureTimeSeconds = 0.5f;
                }
            }, interval: 3f);
            Reg.Toggle("water", tick: () =>
            {
                foreach (var r in List(RainCatcherSaveManager._rainCatchers))
                {
                    if (r._isFrozen) r.SetFrozen(false);
                    if (r._currentVolume >= r._maxVolume - 0.01f) continue;
                    r._currentVolume = r._maxVolume;
                    r.UpdateCollectedRainVisuals();
                }
            }, interval: 4f);
            Reg.Toggle("fastGrow", tick: () => Grow(), interval: 5f);
        }

        /// <summary>Copie sûre d'un registre du jeu (il peut changer pendant qu'on le parcourt).</summary>
        private static List<T> List<T>(Il2CppSystem.Collections.Generic.List<T> src) where T : UnityEngine.Object
        {
            var r = new List<T>();
            if (src != null) for (var i = 0; i < src.Count; i++) if (src[i] != null) r.Add(src[i]);
            return r;
        }

        internal static CookingFireNew FireOf(CookingSurface s)
        {
            var f = s.GetComponentInParent<CookingFireNew>();
            if (f == null) f = s.GetComponentInChildren<CookingFireNew>();
            if (f == null && s.transform.parent != null) f = s.transform.parent.GetComponentInChildren<CookingFireNew>();
            return f;
        }

        private static int Grow()
        {
            var n = 0;
            foreach (var g in List(GardenPlotSaveManager._gardenPlots))
            {
                if (!g._isGrowing || g._growTimeSecondsRemaining <= 1f) continue;
                g._growTimeSecondsRemaining = 0.5f;
                g._visualGrowTimeSecondsRemaining = 0.5f;
                n++;
            }
            return n;
        }

        private static object Blueprints(float radius, Action<StructureCraftingNode> act)
        {
            var src = Scs()._activeStructureNodes;
            var l = new List<StructureCraftingNode>();
            for (var i = 0; i < src.Count; i++)
            {
                var n = src[i];
                if (n != null && Vector3.Distance(n.transform.position, Game.Pos) <= radius) l.Add(n);
            }
            foreach (var n in l) act(n);
            return new { count = l.Count };
        }
    }

    public static class WorldFx
    {
        /// <summary>Emplacement réservé du trainer : n'écrase jamais une sauvegarde du joueur.</summary>
        private const int SaveSlot = 1777777777;

        public static void Register()
        {
            // ── Temps ───────────────────────────────────────────────
            Reg.Act("time.set", a =>
            {
                var h = Mathf.Clamp(a.Num("h", 12), 0, 23.99f);
                var hh = (int)h;
                TimeOfDayHolder.SetDirect(-1, hh, (int)((h - hh) * 60), 0, 0);
                return null;
            });
            Reg.Act("time.day", a => { TimeOfDayHolder.SetDay(Math.Max(1, a.Int("day", 1))); return null; });
            Reg.Do("time.morning", () =>
            {
                var t = TimeOfDayHolder.GetTimeOfDay();
                if (t.Hours >= 6) TimeOfDayHolder.SetDay(t.Days + 1);
                TimeOfDayHolder.SetDirect(-1, 6, 30, 0, 0);
            });
            Reg.Toggle("lockTime", on => TimeOfDayHolder.SetBaseTimeSpeed(on ? 0f : Reg.Val("timeSpeed")));
            Reg.Slider("timeSpeed", 1f, v => { if (!Reg.IsOn("lockTime")) TimeOfDayHolder.SetBaseTimeSpeed(v); });
            Reg.Slider("gameSpeed", 1f, v => { if (Time.timeScale > 0.001f) Time.timeScale = v; }, v =>
            {
                if (Time.timeScale > 0.001f && Math.Abs(Time.timeScale - v) > 0.001f) Time.timeScale = v;
            });

            // ── Saisons et météo ────────────────────────────────────
            Reg.Act("season", a => { SetSeason(a.Int("s")); return null; });
            Reg.Toggle("lockSeason", on => { if (on) SetSeason((int)SeasonsManager.ActiveSeason); else ConsoleCmd.Con()._unlockSeason(""); });
            Reg.Act("weather", a =>
            {
                var w = WeatherSystem.Instance;
                if (w == null) throw new UserError("Météo non chargée.");
                Reg.Force("noRain", false);
                w.SetRainBlocked(false);
                w.StopRaining();
                switch (a.Str("w", "clear"))
                {
                    case "light": w.StartRaining(WeatherSystem.RainType.Light); break;
                    case "heavy": w.StartRaining(WeatherSystem.RainType.Heavy); break;
                    case "cloud": w.ForceRain(WeatherSystem.CloudyDiceValue); break;
                    default: w.ForceRain(WeatherSystem.ClearSkyDiceValue); break;
                }
                return null;
            });
            Reg.Toggle("noRain", on =>
            {
                var w = WeatherSystem.Instance;
                if (w == null) return;
                if (on) w.StopRaining();
                w.SetRainBlocked(on);
            }, () =>
            {
                var w = WeatherSystem.Instance;
                if (w == null) return;
                w.SetRainBlocked(true);
                if (w._currentRainType != WeatherSystem.RainType.None) w.StopRaining();
            }, 2f);
            Reg.Slider("wind", -0.05f, v => { if (v < 0) WindManager.Unlock(); else WindManager.SetAndLockIntensity(v); });

            // ── Nature ──────────────────────────────────────────────
            Reg.Do("trees.regrow", () => ConsoleCmd.Con()._regrowAllTrees("1"));
            Reg.Act("trees.cut", a =>
            {
                TheForest.DebugConsole.CutTreesInRange("", a.Num("radius", 20), out var n);
                return new { count = n };
            });
            Reg.Act("bushes.clear", a => { ConsoleCmd.Con()._clearBushRadius(a.Int("radius", 20).ToString()); return null; });
            Reg.Act("objects.break", a =>
            {
                TheForest.DebugConsole.BreakObjectsInRange("", a.Num("radius", 10), out var n);
                return new { count = n };
            });
            Reg.Act("doors.open", a => { ConsoleCmd.Con()._doorOpen(a.Int("radius", 15).ToString()); return null; });
            Reg.Toggle("noGrass", on =>
            {
                var g = AdvancedTerrainGrass.GrassManager._instance;
                if (g != null) g.DoRenderGrass = !on;
            });
            Reg.Act("pickups.clear", a =>
            {
                var l = Pickups.Near(Game.Pos, a.Num("radius", 5));
                foreach (var p in l) UnityEngine.Object.Destroy(p._destroyTarget != null ? p._destroyTarget : p.gameObject);
                return new { count = l.Count };
            });

            // ── Difficulté (réglages officiels, enregistrés dans la partie) ──
            Reg.Act("diff.get", _ => Difficulty());
            Reg.Act("diff.set", a =>
            {
                var v = a.Str("v");
                switch (a.Str("k"))
                {
                    case "health": GameSetupManager.SetVailEnemyHealthSetting(Lvl(v)); break;
                    case "damage": GameSetupManager.SetVailEnemyDamageSetting(Lvl(v)); break;
                    case "armour": GameSetupManager.SetVailEnemyArmourSetting(Lvl(v)); break;
                    case "aggression": GameSetupManager.SetVailEnemyAggressionSetting(Lvl(v)); break;
                    case "parties": GameSetupManager.SetVailEnemySearchPartiesSetting(Lvl(v)); break;
                    case "animals": GameSetupManager.SetVailAnimalSpawnRateSetting(Lvl(v)); break;
                    case "enemies": GameSetupManager.SetVailEnemySpawnSetting(v == "on"); break;
                    case "pauseInv": GameSetupManager.SetPausedInInventorySetting(v == "on"); break;
                    case "singleUse": GameSetupManager.SetSingleUseContainersSetting(v == "on"); break;
                    case "traps": GameSetupManager.SetPlayersTriggerTrapsSetting(v == "on"); break;
                    default: throw new UserError("Réglage inconnu.");
                }
                return Difficulty();
            });

            // ── Sauvegarde ──────────────────────────────────────────
            Reg.Do("save", () =>
            {
                if (BoltNetwork.isClient) throw new UserError("En multijoueur, seul l'hôte peut sauvegarder la partie.");
                if (LocalPlayer.Stats.IsDead() || LocalPlayer.Stats.IsDying()) throw new UserError("Impossible de sauvegarder à terre.");
                var dir = $"{SaveGameManager._steamUserSaveGameFolder}/{GameSetupManager.GetSaveGameType()}/{SaveSlot}";
                SaveGameManager.Save(dir, "Sons Of The Forest Trainer", false);
            });
        }

        private static LowNormalHighSetting Lvl(string v) => v switch
        {
            "low" => LowNormalHighSetting.Low,
            "high" => LowNormalHighSetting.High,
            _ => LowNormalHighSetting.Normal
        };

        private static Dictionary<string, string> Difficulty()
        {
            static string L(LowNormalHighSetting s)
                => s._intValue == LowNormalHighSetting.LowInt ? "low" : s._intValue == LowNormalHighSetting.HighInt ? "high" : "normal";
            static string B(bool b) => b ? "on" : "off";
            return new Dictionary<string, string>
            {
                ["health"] = L(GameSetupManager.GetVailEnemyHealthSetting()),
                ["damage"] = L(GameSetupManager.GetVailEnemyDamageSetting()),
                ["armour"] = L(GameSetupManager.GetVailEnemyArmourSetting()),
                ["aggression"] = L(GameSetupManager.GetVailEnemyAggressionSetting()),
                ["parties"] = L(GameSetupManager.GetVailEnemySearchPartiesSetting()),
                ["animals"] = L(GameSetupManager.GetVailAnimalSpawnRateSetting()),
                ["enemies"] = B(GameSetupManager.GetVailEnemySpawnSetting()),
                ["pauseInv"] = B(GameSetupManager.GetPausedInInventorySetting()),
                ["singleUse"] = B(GameSetupManager.GetSingleUseContainersSetting()),
                ["traps"] = B(GameSetupManager.GetPlayersTriggerTrapsSetting())
            };
        }

        private static void SetSeason(int s)
        {
            if (SeasonsManager.Instance == null) throw new UserError("Saisons non chargées.");
            ConsoleCmd.Con()._season(s switch { 0 => "spring", 1 => "summer", 2 => "autumn", _ => "winter" });
        }

        public static float CurrentHour()
        {
            var t = TimeOfDayHolder.GetTimeOfDay();
            return t.Hours + t.Minutes / 60f + t.Seconds / 3600f;
        }
    }
}
