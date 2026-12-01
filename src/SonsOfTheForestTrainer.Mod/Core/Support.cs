using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;

namespace SonsOfTheForestTrainer.Core
{
    public static class Options
    {
        public static bool RestoreOnStart;
        public static bool HudToasts = true;
        public static bool PauseOnOpen;
        public static void Load(JsonElement e)
        {
            if (e.ValueKind != JsonValueKind.Object) return;
            if (e.TryGetProperty("restore", out var r)) RestoreOnStart = r.ValueKind == JsonValueKind.True;
            if (e.TryGetProperty("hudToasts", out var h)) HudToasts = h.ValueKind == JsonValueKind.True;
            if (e.TryGetProperty("pause", out var p))
            {
                PauseOnOpen = p.ValueKind == JsonValueKind.True;
                if (!PauseOnOpen) Pause.Set(false);
            }
        }
    }

    /// <summary>Petit fichier d'état dans UserData : options, raccourcis et (si demandé) valeurs.</summary>
    public static class Store
    {
        private static string _path;
        private static float _saveAt;
        /// <summary>Jamais réactivées au lancement : elles gêneraient le chargement ou la prise en main.</summary>
        private static readonly HashSet<string> Transient = new() { "fly", "freecam", "noUi", "noHud", "aiFreeze", "gameSpeed", "lockTime" };

        public static void Init()
        {
            var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "UserData");
            _path = Path.Combine(dir, "SonsOfTheForestTrainer.json");
            try
            {
                // Nom du fichier jusqu'à la version 1.0.1.
                var old = Path.Combine(dir, "SamTrainer.json");
                if (!File.Exists(_path) && File.Exists(old)) File.Move(old, _path);
                if (!File.Exists(_path)) return;
                using var doc = JsonDocument.Parse(File.ReadAllText(_path));
                var e = doc.RootElement;
                if (e.TryGetProperty("options", out var o)) Options.Load(o);
                if (e.TryGetProperty("hotkeys", out var h)) Hotkeys.Load(h);
                if (Options.RestoreOnStart && e.TryGetProperty("state", out var s))
                    foreach (var p in s.EnumerateObject())
                        if (!Transient.Contains(p.Name) && Reg.Features.TryGetValue(p.Name, out var f)) Reg.Guard(f, () => f.SetJson(p.Value));
                if (e.TryGetProperty("labels", out var l))
                    foreach (var p in new Args(l.Clone()).Pairs()) Hud.Labels[p.Key] = p.Value;
            }
            catch (Exception ex) { Log.Warn("Lecture des réglages : " + ex.Message); }
        }

        public static void Dirty() => _saveAt = Time.unscaledTime + 2f;

        public static void Tick()
        {
            if (_saveAt == 0 || Time.unscaledTime < _saveAt) return;
            _saveAt = 0;
            try
            {
                var json = JsonSerializer.Serialize(new
                {
                    options = new { restore = Options.RestoreOnStart, hudToasts = Options.HudToasts, pause = Options.PauseOnOpen },
                    hotkeys = Hotkeys.Export(),
                    labels = Hud.Labels,
                    state = Reg.State()
                }, new JsonSerializerOptions { WriteIndented = true });
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, json);
            }
            catch (Exception ex) { Log.Warn("Écriture des réglages : " + ex.Message); }
        }
    }

    /// <summary>Raccourcis : identifiant d'option → « Ctrl+F2 », « Keypad1 »…</summary>
    public static class Hotkeys
    {
        private sealed class Bind { public string Id, Text; public KeyCode Key; public bool Ctrl, Shift, Alt; }
        private static readonly List<Bind> Binds = new();

        public static void Load(JsonElement e)
        {
            Binds.Clear();
            if (e.ValueKind != JsonValueKind.Object) return;
            foreach (var p in e.EnumerateObject())
            {
                var b = Parse(p.Value.GetString());
                if (b == null) continue;
                b.Id = p.Name; Binds.Add(b);
            }
        }

        public static Dictionary<string, string> Export()
        {
            var d = new Dictionary<string, string>();
            foreach (var b in Binds) d[b.Id] = b.Text;
            return d;
        }

        private static Bind Parse(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            var b = new Bind { Text = s };
            foreach (var part in s.Split('+'))
            {
                switch (part.Trim().ToLowerInvariant())
                {
                    case "ctrl": b.Ctrl = true; break;
                    case "shift": b.Shift = true; break;
                    case "alt": b.Alt = true; break;
                    default: if (Enum.TryParse<KeyCode>(part.Trim(), true, out var k)) b.Key = k; break;
                }
            }
            return b.Key == KeyCode.None ? null : b;
        }

        public static void Tick()
        {
            if (Binds.Count == 0 || !Input.anyKeyDown || !Application.isFocused || SonsSdk.GameState.IsInConsole || InTextField()) return;
            var ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            var alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            foreach (var b in Binds)
            {
                if (!Input.GetKeyDown(b.Key)) continue;
                // Sans modificateur dans le raccourci, on l'accepte même en sprintant (Maj) ou accroupi (Ctrl).
                if ((b.Ctrl && !ctrl) || (b.Shift && !shift) || (b.Alt && !alt)) continue;
                Fire(b.Id);
            }
        }

        /// <summary>Le joueur écrit (clavardage, nom de repère…) : les raccourcis doivent se taire.</summary>
        private static bool InTextField()
        {
            try
            {
                var go = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
                if (go == null) return false;
                var f = go.GetComponent<TMPro.TMP_InputField>();
                return f != null && f.isFocused;
            }
            catch { return false; }
        }

        private static void Fire(string id)
        {
            if (Reg.Features.TryGetValue(id, out var f) && f is Toggle t)
            {
                t.Set(!t.On);
                Bridge.Send(new { t = "state", id, value = t.On });
                Hud.Feature(id, t.On);
                Store.Dirty();
            }
            else if (Reg.Acts.ContainsKey(id))
            {
                Bridge.Run(id, default, 0);
                Hud.Feature(id, null);
            }
        }
    }

    /// <summary>Petites notifications dessinées dans le jeu, sans ouvrir l'interface.</summary>
    public static class Hud
    {
        private sealed class Item { public string Text; public Color Color; public float End; }
        private static readonly List<Item> Items = new();
        /// <summary>Noms lisibles envoyés par l'interface (id → libellé).</summary>
        public static readonly Dictionary<string, string> Labels = new();
        private static Texture2D _white;
        private static GUIStyle _style, _small;

        public static readonly Color Ember = new(1f, 0.48f, 0.24f);
        public static readonly Color Moss = new(0.62f, 0.83f, 0.42f);
        public static readonly Color Ash = new(0.62f, 0.65f, 0.6f);

        private static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                    _white.hideFlags = HideFlags.HideAndDontSave;
                }
                return _white;
            }
        }

        private static GUIStyle Make(int size, TextAnchor anchor)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(size * S), fontStyle = FontStyle.Bold, alignment = anchor, wordWrap = false };
            s.normal.textColor = Color.white;
            return s;
        }
        /// <summary>Échelle d'affichage : même taille apparente en 1080p et en 4K.</summary>
        public static float S { get; private set; } = 1f;
        public static void Fit()
        {
            var s = Mathf.Max(0.75f, Screen.height / 1080f);
            if (Mathf.Abs(s - S) < 0.01f) return;
            S = s; _style = null; _small = null;
        }
        public static GUIStyle Style { get { Fit(); return _style ??= Make(17, TextAnchor.MiddleLeft); } }
        public static GUIStyle Small { get { Fit(); return _small ??= Make(13, TextAnchor.UpperCenter); } }

        public static string Label(string id) => Labels.TryGetValue(id, out var l) ? l : id;

        public static void Feature(string id, bool? on)
            => Push(Label(id) + (on == null ? "" : on.Value ? "   activé" : "   désactivé"), on == false ? Ash : on == true ? Moss : Ember);

        public static void Toast(string text, bool error = false) => Push(text, error ? Ember : Moss);

        private static void Push(string text, Color c)
        {
            if (!Options.HudToasts) return;
            Items.Add(new Item { Text = text, Color = c, End = Time.unscaledTime + 2.6f });
            if (Items.Count > 5) Items.RemoveAt(0);
        }

        public static void Rect(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new UnityEngine.Rect(x, y, w, h), White);
            GUI.color = old;
        }

        public static void OnGUI()
        {
            if (Items.Count == 0) return;
            Fit();
            var now = Time.unscaledTime;
            var y = Screen.height * 0.62f;
            for (var i = Items.Count - 1; i >= 0; i--)
            {
                var it = Items[i];
                var left = it.End - now;
                if (left <= 0) { Items.RemoveAt(i); continue; }
                var a = Mathf.Clamp01(left / 0.4f);
                var st = Style;
                var slide = (1 - Mathf.Clamp01((2.6f - left) / 0.12f)) * -40f * S;
                var w = (60f + it.Text.Length * 9.5f) * S;
                float x = 28 * S + slide, h = 36 * S;
                Rect(x, y, w, h, new Color(0.04f, 0.055f, 0.05f, 0.86f * a));
                Rect(x, y, 4 * S, h, new Color(it.Color.r, it.Color.g, it.Color.b, a));
                var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new UnityEngine.Rect(x + 18 * S, y, w, h), it.Text, st);
                GUI.color = old;
                y -= 42 * S;
            }
        }
    }
}
