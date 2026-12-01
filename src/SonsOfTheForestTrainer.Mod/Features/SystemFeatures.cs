using System;
using System.Collections.Generic;
using System.IO;
using SonsOfTheForestTrainer.Core;
using Sons.Ai.Vail;
using Sons.Atmosphere;
using Sons.Environment;
using Sons.Gameplay.GPS;
using Sons.Items.Core;
using TheForest;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    /// <summary>Passerelle vers la console de développement du jeu (plus de 300 commandes).</summary>
    public static class ConsoleCmd
    {
        /// <summary>Accès direct aux fonctions, sans message à l'écran.</summary>
        public static DebugConsole Con()
        {
            var c = DebugConsole.Instance;
            if (c == null) throw new UserError("La console du jeu n'est pas encore disponible.");
            return c;
        }

        /// <summary>Commande tapée par l'utilisateur : le jeu affiche sa réponse à l'écran.</summary>
        private static void Exec(string cmd)
        {
            var c = Con();
            DebugConsole.SetCheatsAllowed(true);
            c.SendCommand(cmd);
        }

        public static void Register()
        {
            Reg.Act("console", a =>
            {
                var s = a.Str("cmd").Trim();
                if (s.Length == 0) throw new UserError("Commande vide.");
                Exec(s);
                return null;
            });
            Reg.Act("console.list", _ =>
            {
                var r = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var m in typeof(DebugConsole).GetMethods())
                {
                    if (m.Name.Length < 3 || m.Name[0] != '_' || m.Name.StartsWith("__") || m.GetParameters().Length != 1) continue;
                    r.Add(m.Name.Substring(1).ToLowerInvariant());
                }
                try
                {
                    var l = DebugConsole.Instance?._commandShortList;
                    if (l != null) for (var i = 0; i < l.Count; i++) if (!string.IsNullOrEmpty(l[i])) r.Add(l[i].ToLowerInvariant());
                }
                catch { /* liste non construite */ }
                return r;
            }, menu: true);
        }
    }

    public static class Telemetry
    {
        private static float _nextFast, _nextSlow;
        /// <summary>L'interface affiche la carte : il faut envoyer les créatures.</summary>
        public static bool WantActors;

        public static void Hello()
        {
            var ids = new List<string>(Reg.Features.Keys);
            Bridge.Send(new
            {
                t = "hello",
                ver = TrainerMod.Version,
                game = Application.version,
                features = ids,
                actions = new List<string>(Reg.Acts.Keys),
                state = Reg.State(),
                hotkeys = Hotkeys.Export(),
                options = new { restore = Options.RestoreOnStart, hudToasts = Options.HudToasts, pause = Options.PauseOnOpen },
                inWorld = Game.InWorld,
                cache = Extract.Dir
            });
            _nextSlow = 0;
        }

        public static void Tick()
        {
            if (!Bridge.Connected || !Game.InWorld) return;
            var now = Time.unscaledTime;
            if (now >= _nextFast)
            {
                _nextFast = now + 0.2f;
                try { Fast(); } catch (Exception ex) { Once("fast", ex); }
            }
            if (now >= _nextSlow)
            {
                _nextSlow = now + 1f;
                try { Slow(); } catch (Exception ex) { Once("slow", ex); }
            }
        }

        private static readonly HashSet<string> Logged = new();
        private static void Once(string k, Exception ex) { if (Logged.Add(k)) Log.Warn($"Télémétrie {k} : {ex}"); }

        private static void Fast()
        {
            var v = LocalPlayer.Vitals;
            var p = Game.Pos;
            var t = TimeOfDayHolder.GetTimeOfDay();
            Bridge.Send(new
            {
                t = "tick",
                hp = v.GetHealthFactor(),
                st = v.GetStaminaFactor(),
                food = v.GetFullnessFactor(),
                water = v.GetHydrationFactor(),
                rest = v.GetRestFactor(),
                temp = LocalPlayer.Stats._bodyTemperature,
                str = v.CurrentStrengthLevel,
                x = p.x, y = p.y, z = p.z,
                yaw = Game.Cam != null ? Game.Cam.transform.eulerAngles.y : 0,
                day = t.Days,
                hour = WorldFx.CurrentHour(),
                season = (int)SeasonsManager.ActiveSeason,
                cave = LocalPlayer.IsInCaves,
                focus = Application.isFocused
            });
        }

        private static void Slow()
        {
            var l = new List<object>();
            if (WantActors && VailWorldSimulation.TryGetInstance(out var sim) && sim != null)
            {
                var all = sim.GetAllActors();
                if (all != null)
                    for (var i = 0; i < all.Length && l.Count < 2500; i++)
                    {
                        var a = all[i];
                        if (a == null || a.IsDead()) continue;
                        var pos = a.Position();
                        l.Add(new
                        {
                            i = a._uniqueId,
                            n = Names.Actor(a.TypeId),
                            k = Ai.Kind(a.TypeId, a.ClassId),
                            x = Mathf.Round(pos.x), y = Mathf.Round(pos.y), z = Mathf.Round(pos.z),
                            on = a.IsRealActor
                        });
                    }
            }
            var players = new List<object>();
            var pl = Endnight.Utilities.PlayerLocation._players;
            if (pl != null)
                for (var i = 0; i < pl.Count; i++)
                {
                    var q = pl[i];
                    if (q == null || q.IsLocalPlayer) continue;
                    var pos = q.transform.position;
                    string n = null;
                    try { n = q.state?.name; } catch { /* nom pas encore reçu */ }
                    players.Add(new { n = string.IsNullOrWhiteSpace(n) ? "Joueur " + (players.Count + 2) : n, x = pos.x, y = pos.y, z = pos.z });
                }
            Bridge.Send(new { t = "actors", list = WantActors ? l : null, players, host = BoltNetwork.isServerOrNotRunning, mp = Game.Multiplayer });
        }
    }

    /// <summary>
    /// Copie les icônes d'objets et la carte GPS du jeu installé vers un cache local, pour l'affichage.
    /// Rien n'est redistribué : chaque joueur génère le sien depuis sa propre copie du jeu.
    /// </summary>
    public static class Extract
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SonsOfTheForestTrainer", "cache");
        private static Queue<(int id, Texture tex)> _queue;
        private static bool _mapDone, _sentDone;
        private static float _mapTry;
        private static int _mapTries;
        private static int _made;

        public static void Tick()
        {
            if (!Bridge.Connected || !Game.InWorld) return;
            if (_queue == null) BuildQueue();
            if (_queue.Count > 0)
            {
                // Deux icônes par image : aucun à-coup visible.
                for (var i = 0; i < 2 && _queue.Count > 0; i++)
                {
                    var (id, tex) = _queue.Dequeue();
                    try { if (tex != null && Save(tex, Path.Combine(Dir, "icons", id + ".png"), 96)) _made++; }
                    catch (Exception ex) { Log.Warn($"Icône {id} : {ex.Message}"); }
                }
                return;
            }
            if (!_sentDone) { _sentDone = true; Bridge.Send(new { t = "icons", made = _made }); }
            if (!_mapDone && _mapTries < 8 && Time.unscaledTime > _mapTry) { _mapTry = Time.unscaledTime + 15f; _mapTries++; TryMap(); }
        }

        private static void BuildQueue()
        {
            _queue = new Queue<(int, Texture)>();
            try
            {
                Directory.CreateDirectory(Path.Combine(Dir, "icons"));
                _mapDone = File.Exists(Path.Combine(Dir, "map.png")) && File.Exists(Path.Combine(Dir, "map.json"));
                var all = ItemDatabaseManager.Items;
                for (var i = 0; i < all.Count; i++)
                {
                    var it = all[i];
                    var tex = it?.UiData?._icon;
                    if (tex == null || File.Exists(Path.Combine(Dir, "icons", it.Id + ".png"))) continue;
                    _queue.Enqueue((it.Id, tex));
                }
            }
            catch (Exception ex) { Log.Warn("Cache : " + ex.Message); }
        }

        private static bool Save(Texture tex, string path, int size)
        {
            var scale = Mathf.Min(1f, size / (float)Mathf.Max(tex.width, tex.height));
            int w = Mathf.Max(1, (int)(tex.width * scale)), h = Mathf.Max(1, (int)(tex.height * scale));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var t2 = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t2.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                t2.Apply();
                var png = ImageConversion.EncodeToPNG(t2);
                UnityEngine.Object.Destroy(t2);
                if (png == null || png.Length == 0) return false;
                File.WriteAllBytes(path, png);
                return true;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static void TryMap()
        {
            try
            {
                var arr = Resources.FindObjectsOfTypeAll<GPSTrackerSystem>();
                for (var i = 0; i < arr.Length; i++)
                {
                    var g = arr[i];
                    var sm = g == null ? null : g._surfaceMap;
                    if (sm == null) continue;
                    Texture tex = null;
                    var raw = sm.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
                    if (raw != null) tex = raw.texture;
                    if (tex == null)
                    {
                        var img = sm.GetComponentInChildren<UnityEngine.UI.Image>(true);
                        if (img != null && img.sprite != null) tex = img.sprite.texture;
                    }
                    if (tex == null) continue;
                    if (!Save(tex, Path.Combine(Dir, "map.png"), 2048)) continue;
                    var ws = g._worldSize;
                    // _worldSize est une demi-largeur : le monde va de -x à +x.
                    File.WriteAllText(Path.Combine(Dir, "map.json"), System.Text.Json.JsonSerializer.Serialize(new { w = ws.x * 2, h = ws.y * 2, tw = tex.width, th = tex.height }));
                    _mapDone = true;
                    Bridge.Send(new { t = "map" });
                    Log.Info($"Carte extraite ({tex.width}x{tex.height}, monde {ws.x}x{ws.y}).");
                    return;
                }
            }
            catch (Exception ex) { Log.Warn("Carte : " + ex.Message); _mapDone = true; }
        }
    }
}
