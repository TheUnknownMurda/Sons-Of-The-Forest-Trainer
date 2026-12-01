using System;
using System.Collections.Generic;
using SonsOfTheForestTrainer.Core;
using Sons.Ai.Vail;
using Sons.Gameplay;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace SonsOfTheForestTrainer.Features
{
    public static class Visuals
    {
        private sealed class Mark { public Transform T; public string Label; public Color C; public float H; }
        private static readonly List<Mark> Marks = new();
        private static float _nextScan;
        private static GameObject _lamp;
        private const float LampHeight = 11f;
        private static int _espItem;

        private static readonly Color CCannibal = new(1f, 0.42f, 0.24f);
        private static readonly Color CCreepy = new(0.93f, 0.28f, 0.55f);
        private static readonly Color CAnimal = new(0.68f, 0.85f, 0.45f);
        private static readonly Color CFriend = new(0.4f, 0.85f, 0.95f);
        private static readonly Color CItem = new(1f, 0.83f, 0.4f);

        public static void Register()
        {
            Reg.Toggle("esp.enemy");
            Reg.Toggle("esp.animal");
            Reg.Toggle("esp.friend");
            Reg.Toggle("esp.item");
            Reg.Slider("esp.range", 150f);
            Reg.Act("esp.setItem", a => { _espItem = a.Int("id"); _nextScan = 0; return null; });

            Reg.Slider("fov", 0f, v => Sons.FieldOfView.FovManager.SetGlobalOffset((int)v));
            Reg.Toggle("noFog", on => SetFog(!on), () => SetFog(false), 2f);
            Reg.Toggle("lamp", SetLamp, () =>
            {
                if (_lamp == null) SetLamp(true);
                if (_lamp != null) _lamp.transform.position = Game.Pos + Vector3.up * LampHeight;
            });
            Reg.Slider("lampPower", 1f, _ => { if (Reg.IsOn("lamp")) { SetLamp(false); SetLamp(true); } });
            Reg.Toggle("noHud", on => ConsoleCmd.Con()._showHud(on ? "off" : "on"));
            Reg.Toggle("noUi", on => ConsoleCmd.Con()._showui(on ? "off" : "on"));
            Reg.Toggle("fps", on => ConsoleCmd.Con()._showFps(on ? "on" : "off"));
            Reg.Toggle("coords");
            Reg.Toggle("crosshair");
            Reg.Toggle("freecam", on => ConsoleCmd.Con()._freecamera(on ? "on" : "off"));
        }

        private static void SetFog(bool on)
        {
            var vols = VolumeManager.instance?.m_Volumes;
            if (vols == null) return;
            for (var i = 0; i < vols.Count; i++)
            {
                var prof = vols[i] == null ? null : vols[i].profileRef;
                var comps = prof == null ? null : prof.components;
                if (comps == null) continue;
                for (var k = 0; k < comps.Count; k++)
                {
                    var f = comps[k]?.TryCast<Fog>();
                    if (f == null || f.enabled == null) continue;
                    var b = Base.Keep("fog" + f.GetInstanceID(), () => f.enabled.value ? 1 : 0) > 0.5f;
                    f.enabled.value = on && b;
                }
            }
        }

        public static string LampState() => _lamp == null ? "éteinte" : "à " + Vector3.Distance(_lamp.transform.position, Game.Pos).ToString("0.0") + " m";

        public static string FogState()
        {
            var vols = VolumeManager.instance?.m_Volumes;
            int on = 0, all = 0;
            for (var i = 0; vols != null && i < vols.Count; i++)
            {
                var comps = vols[i] == null || vols[i].profileRef == null ? null : vols[i].profileRef.components;
                for (var k = 0; comps != null && k < comps.Count; k++)
                {
                    var f = comps[k]?.TryCast<Fog>();
                    if (f == null || f.enabled == null) continue;
                    all++;
                    if (f.enabled.value) on++;
                }
            }
            return $"{on}/{all} sur {vols?.Count}";
        }

        private static void SetLamp(bool on)
        {
            if (_lamp != null) { UnityEngine.Object.Destroy(_lamp); _lamp = null; }
            if (!on) return;
            // Une lumière haute et sans ombre, qui suit le joueur : elle traverse le plafond des grottes
            // et, assez loin, elle n'éblouit pas les mains comme une lampe collée à la caméra.
            _lamp = new GameObject("TrainerLamp");
            _lamp.transform.position = Game.Pos + Vector3.up * LampHeight;
            var l = _lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.97f, 0.92f);
            var hd = _lamp.AddComponent<HDAdditionalLightData>();
            l.shadows = LightShadows.None;
            hd.EnableShadows(false);
            hd.affectsVolumetric = false;
            hd.lightlayersMask = LightLayerEnum.Everything;
            hd.SetRange(120f);
            hd.SetIntensity(14_000_000f * Reg.Val("lampPower"), LightUnit.Lumen);
        }

        private static void Scan()
        {
            Marks.Clear();
            var range = Reg.Val("esp.range");
            var me = Game.Pos;
            bool e = Reg.IsOn("esp.enemy"), an = Reg.IsOn("esp.animal"), fr = Reg.IsOn("esp.friend");
            if (e || an || fr)
            {
                var l = VailActorManager._instance?._activeActors;
                if (l != null)
                    for (var i = 0; i < l.Count; i++)
                    {
                        var a = l[i];
                        if (a == null || a.IsDead()) continue;
                        var k = Ai.Kind(a.TypeId, a.ClassId);
                        if (k is "cannibal" or "creepy" ? !e : k == "animal" ? !an : k == "friend" ? !fr : true) continue;
                        if (Vector3.Distance(me, a.transform.position) > range) continue;
                        Marks.Add(new Mark
                        {
                            T = a.transform,
                            Label = Names.Actor(a.TypeId),
                            C = k switch { "cannibal" => CCannibal, "creepy" => CCreepy, "animal" => CAnimal, _ => CFriend },
                            H = k == "animal" ? 0.8f : 1.9f
                        });
                    }
            }
            if (Reg.IsOn("esp.item"))
            {
                var n = 0;
                foreach (var p in Pickups.Near(me, _espItem == 0 ? Math.Min(range, 60f) : range))
                {
                    if (n >= 150) break;
                    if (_espItem != 0 && p._itemId != _espItem) continue;
                    if (!Sons.Items.Core.ItemDatabaseManager.TryFindItemById(p._itemId, out var it) || it == null) continue;
                    Marks.Add(new Mark { T = p.transform, Label = Items.Clean(Items.Title(it)), C = CItem, H = 0.2f });
                    n++;
                }
            }
        }

        public static void OnGUI()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Hud.Fit();
            if (Reg.IsOn("coords"))
            {
                var p = Game.Pos;
                var st = Hud.Style;
                var s = $"X {p.x:0}   Y {p.y:0}   Z {p.z:0}";
                Hud.Rect(28 * Hud.S, 28 * Hud.S, 250 * Hud.S, 32 * Hud.S, new Color(0.04f, 0.055f, 0.05f, 0.8f));
                GUI.Label(new Rect(42 * Hud.S, 28 * Hud.S, 300 * Hud.S, 32 * Hud.S), s, st);
            }
            if (Reg.IsOn("crosshair") && !LocalPlayer.IsInInventory)
            {
                float cx = Screen.width / 2f, cy = Screen.height / 2f, g = 4 * Hud.S, l = 7 * Hud.S, t = Mathf.Max(1f, 1.5f * Hud.S);
                for (var pass = 0; pass < 2; pass++)
                {
                    // Un liseré sombre sous le trait clair : visible sur la neige comme de nuit.
                    var o = pass == 0 ? Hud.S : 0f;
                    var c = pass == 0 ? new Color(0, 0, 0, 0.55f) : new Color(1f, 1f, 1f, 0.9f);
                    Hud.Rect(cx - g - l - o, cy - t / 2 - o, l + 2 * o, t + 2 * o, c);
                    Hud.Rect(cx + g - o, cy - t / 2 - o, l + 2 * o, t + 2 * o, c);
                    Hud.Rect(cx - t / 2 - o, cy - g - l - o, t + 2 * o, l + 2 * o, c);
                    Hud.Rect(cx - t / 2 - o, cy + g - o, t + 2 * o, l + 2 * o, c);
                }
            }
            if (!(Reg.IsOn("esp.enemy") || Reg.IsOn("esp.animal") || Reg.IsOn("esp.friend") || Reg.IsOn("esp.item"))) { Marks.Clear(); return; }
            if (Time.unscaledTime > _nextScan)
            {
                _nextScan = Time.unscaledTime + (Reg.IsOn("esp.item") ? 1.5f : 0.4f);
                Scan();
            }
            var cam = Game.Cam;
            if (cam == null || LocalPlayer.IsInInventory) return;
            var me = Game.Pos;
            var sx = Screen.width / (float)cam.pixelWidth;
            var sy = Screen.height / (float)cam.pixelHeight;
            var drawn = 0;
            foreach (var m in Marks)
            {
                if (m.T == null) continue;
                if (++drawn > 160) break;
                var pos = m.T.position;
                var foot = cam.WorldToScreenPoint(pos);
                if (foot.z <= 0.3f) continue;
                var head = cam.WorldToScreenPoint(pos + Vector3.up * m.H);
                var x = head.x * sx;
                var y = Screen.height - head.y * sy;
                var fy = Screen.height - foot.y * sy;
                var h = Mathf.Max(6f * Hud.S, fy - y);
                var w = h * 0.42f;
                var c = m.C;
                if (m.H > 0.5f)
                {
                    // Coins seulement : lisible sans masquer la cible.
                    var t = 2f * Hud.S; var len = Mathf.Max(4f * Hud.S, w * 0.28f);
                    Hud.Rect(x - w / 2, y, len, t, c); Hud.Rect(x - w / 2, y, t, len, c);
                    Hud.Rect(x + w / 2 - len, y, len, t, c); Hud.Rect(x + w / 2, y, t, len, c);
                    Hud.Rect(x - w / 2, fy, len, t, c); Hud.Rect(x - w / 2, fy - len, t, len, c);
                    Hud.Rect(x + w / 2 - len, fy, len, t, c); Hud.Rect(x + w / 2, fy - len, t, len, c);
                }
                else Hud.Rect(x - 3 * Hud.S, y - 3 * Hud.S, 6 * Hud.S, 6 * Hud.S, c);
                var d = Vector3.Distance(me, pos);
                var old = GUI.color;
                var sm = Hud.Small;
                float tw = 240 * Hud.S, th = 22 * Hud.S;
                var txt = $"{m.Label}  {d:0} m";
                GUI.color = new Color(0, 0, 0, 0.9f);
                GUI.Label(new Rect(x - tw / 2 + Hud.S, fy + 3 * Hud.S, tw, th), txt, sm);
                GUI.color = c;
                GUI.Label(new Rect(x - tw / 2, fy + 2 * Hud.S, tw, th), txt, sm);
                GUI.color = old;
            }
        }
    }

    public static class Names
    {
        public static string Actor(VailActorTypeId t) => t switch
        {
            VailActorTypeId.Robby => "Kelvin",
            VailActorTypeId.Virginia => "Virginia",
            VailActorTypeId.Rabbit => "Lapin",
            VailActorTypeId.Squirrel => "Écureuil",
            VailActorTypeId.Turtle => "Tortue de mer",
            VailActorTypeId.LandTurtle => "Tortue",
            VailActorTypeId.Shark => "Requin",
            VailActorTypeId.Seagull => "Goéland",
            VailActorTypeId.Eagle => "Aigle",
            VailActorTypeId.Duck => "Canard",
            VailActorTypeId.Moose => "Orignal",
            VailActorTypeId.Deer => "Cerf",
            VailActorTypeId.Bat => "Chauve-souris",
            VailActorTypeId.Bluebird => "Merle bleu",
            VailActorTypeId.Hummingbird => "Colibri",
            VailActorTypeId.KillerWhale => "Orque",
            VailActorTypeId.Salmon => "Saumon",
            VailActorTypeId.Raccoon => "Raton laveur",
            VailActorTypeId.Skunk => "Mouffette",
            VailActorTypeId.Baby => "Bébé mutant",
            VailActorTypeId.Twins => "Jumeaux",
            VailActorTypeId.Demon => "Démon",
            VailActorTypeId.DemonBoss => "Boss démon",
            VailActorTypeId.BossMutant => "Boss mutant",
            VailActorTypeId.HeavyMale => "Brute",
            VailActorTypeId.FatMale => "Cannibale costaud",
            VailActorTypeId.FatFemale => "Cannibale costaude",
            VailActorTypeId.FacelessMale => "Sans-visage",
            VailActorTypeId.PaintedMale => "Peint",
            VailActorTypeId.PaintedFemale => "Peinte",
            VailActorTypeId.MuddyMale => "Boueux",
            VailActorTypeId.MuddyFemale => "Boueuse",
            VailActorTypeId.GoldMask => "Masque d'or",
            VailActorTypeId.CreepyVirginia => "Virginia mutante",
            _ => t.ToString()
        };
    }
}
