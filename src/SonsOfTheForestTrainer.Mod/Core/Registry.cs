using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace SonsOfTheForestTrainer.Core
{
    /// <summary>Une option du trainer. L'interface n'en connaît que l'identifiant et la valeur.</summary>
    public abstract class Feature
    {
        public string Id;
        public int Errors;
        public string LastError;
        /// <summary>Vrai tant qu'une valeur modifiée est posée dans le jeu (même si l'option vient d'être coupée au menu).</summary>
        protected bool Applied;
        private float _retryAt;
        public abstract object Value { get; }
        public abstract void SetJson(JsonElement v);
        public abstract bool Active { get; }
        public abstract bool HasTick { get; }
        public virtual void Tick() { }
        protected abstract void DoApply();

        protected void ApplyNow()
        {
            if (!Game.InWorld) return;
            var ok = Reg.Guard(this, DoApply);
            Applied = Active;
            // Un système du jeu pas encore chargé : on retente un peu plus tard.
            _retryAt = !ok && Active && Errors < 5 ? UnityEngine.Time.unscaledTime + 2f : 0;
        }

        public void RetryIfNeeded()
        {
            if (_retryAt == 0 || UnityEngine.Time.unscaledTime < _retryAt) return;
            _retryAt = 0;
            ApplyNow();
        }

        /// <summary>Réapplique la valeur quand une partie est chargée.</summary>
        public void Reapply()
        {
            if (Active || Applied) ApplyNow();
        }
        public abstract void Reset();
    }

    public sealed class Toggle : Feature
    {
        public bool On;
        public Action<bool> Apply;
        public Action OnTick;
        public float Interval;
        private float _next;
        public override object Value => On;
        public override bool Active => On;
        public override void SetJson(JsonElement v) => Set(v.ValueKind == JsonValueKind.True);
        public void Set(bool on)
        {
            if (On == on) return;
            On = on;
            _next = 0;
            Errors = 0;
            ApplyNow();
        }
        protected override void DoApply() => Apply?.Invoke(On);
        public override bool HasTick => OnTick != null;
        public override void Tick()
        {
            if (!On || OnTick == null) return;
            if (Interval > 0)
            {
                var t = UnityEngine.Time.unscaledTime;
                if (t < _next) return;
                _next = t + Interval;
            }
            OnTick();
        }
        public override void Reset() => Set(false);
    }

    public sealed class Slider : Feature
    {
        public float V, Default;
        public Action<float> Apply;
        public Action<float> OnTick;
        public float Interval;
        private float _next;
        public override object Value => V;
        public override bool Active => Math.Abs(V - Default) > 0.0001f;
        public override void SetJson(JsonElement v) => Set((float)v.GetDouble());
        public void Set(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return;
            V = v;
            ApplyNow();
        }
        protected override void DoApply() => Apply?.Invoke(V);
        public override bool HasTick => OnTick != null;
        public override void Tick()
        {
            if (OnTick == null || !Active) return;
            if (Interval > 0)
            {
                var t = UnityEngine.Time.unscaledTime;
                if (t < _next) return;
                _next = t + Interval;
            }
            OnTick(V);
        }
        public override void Reset() { if (Active) Set(Default); }
    }

    public sealed class Act
    {
        public string Id;
        public bool MenuAllowed;
        public Func<Args, object> Run;
    }

    /// <summary>Arguments d'une action, lus sans jamais lever d'exception.</summary>
    public readonly struct Args
    {
        private readonly JsonElement _e;
        private readonly bool _has;
        public Args(JsonElement e) { _e = e; _has = e.ValueKind == JsonValueKind.Object; }
        private bool Get(string k, out JsonElement v) { v = default; return _has && _e.TryGetProperty(k, out v); }
        public bool Has(string k) => Get(k, out _);
        public string Str(string k, string d = "") => Get(k, out var v) ? (v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()) : d;
        public float Num(string k, float d = 0)
        {
            if (!Get(k, out var v)) return d;
            if (v.ValueKind == JsonValueKind.Number) return (float)v.GetDouble();
            return float.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : d;
        }
        public int Int(string k, int d = 0) => (int)Num(k, d);
        public bool Bool(string k, bool d = false) => Get(k, out var v) ? v.ValueKind == JsonValueKind.True : d;
        public List<Args> Objs(string k)
        {
            var r = new List<Args>();
            if (!Get(k, out var v)) return r;
            if (v.ValueKind == JsonValueKind.Array) foreach (var x in v.EnumerateArray()) r.Add(new Args(x));
            return r;
        }
        public List<KeyValuePair<string, string>> Pairs()
        {
            var r = new List<KeyValuePair<string, string>>();
            if (_has) foreach (var p in _e.EnumerateObject()) r.Add(new(p.Name, p.Value.ToString()));
            return r;
        }
    }

    /// <summary>Erreur destinée à être affichée telle quelle à l'utilisateur.</summary>
    public sealed class UserError : Exception { public UserError(string m) : base(m) { } }

    public static class Reg
    {
        public static readonly Dictionary<string, Feature> Features = new();
        public static readonly Dictionary<string, Act> Acts = new();

        public static Toggle Toggle(string id, Action<bool> apply = null, Action tick = null, float interval = 0)
        {
            var t = new Toggle { Id = id, Apply = apply, OnTick = tick, Interval = interval };
            Features[id] = t; return t;
        }
        public static Slider Slider(string id, float def, Action<float> apply = null, Action<float> tick = null, float interval = 0)
        {
            var s = new Slider { Id = id, Default = def, V = def, Apply = apply, OnTick = tick, Interval = interval };
            Features[id] = s; return s;
        }
        public static void Act(string id, Func<Args, object> run, bool menu = false) => Acts[id] = new Act { Id = id, Run = run, MenuAllowed = menu };
        public static void Do(string id, Action run, bool menu = false) => Act(id, _ => { run(); return null; }, menu);

        public static bool IsOn(string id) => Features.TryGetValue(id, out var f) && f is Toggle t && t.On;
        public static float Val(string id) => Features.TryGetValue(id, out var f) && f is Slider s ? s.V : 0;

        /// <summary>Change une option depuis le mod et prévient l'interface.</summary>
        public static void Force(string id, bool on)
        {
            if (!Features.TryGetValue(id, out var f) || f is not Toggle t || t.On == on) return;
            t.Set(on);
            Bridge.Send(new { t = "state", id, value = on });
        }

        /// <summary>Exécute du code d'option sans jamais laisser une exception remonter dans le jeu.</summary>
        public static bool Guard(Feature f, Action a)
        {
            try { a(); f.Errors = 0; return true; }
            catch (Exception ex)
            {
                f.Errors++;
                f.LastError = ex.Message;
                if (f.Errors == 1) Log.Warn($"[{f.Id}] {ex}");
                if (ex is UserError && f.Errors == 1) Bridge.Toast(ex.Message, "error");
                if (f.Errors >= 5 && f is Toggle { On: true } t)
                {
                    t.On = false;
                    Bridge.Send(new { t = "state", id = f.Id, value = false });
                    Bridge.Toast($"Option « {Hud.Label(f.Id)} » désactivée : {ex.Message}", "error");
                }
                return false;
            }
        }

        public static void TickAll()
        {
            foreach (var f in Features.Values)
            {
                if (!f.Active) continue;
                f.RetryIfNeeded();
                if (f.HasTick) Guard(f, f.Tick);
            }
        }
        public static void ReapplyAll() { foreach (var f in Features.Values) { f.Errors = 0; f.Reapply(); } }

        public static Dictionary<string, object> State()
        {
            var d = new Dictionary<string, object>();
            foreach (var f in Features.Values) d[f.Id] = f.Value;
            return d;
        }
    }

    public static class Log
    {
        public static void Info(string m) => RedLoader.RLog.Msg("[SOTF Trainer] " + m);
        public static void Warn(string m) => RedLoader.RLog.Warning("[SOTF Trainer] " + m);
    }
}
