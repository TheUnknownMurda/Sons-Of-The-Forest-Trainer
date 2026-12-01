using System;
using System.Collections.Generic;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Core
{
    public static class Game
    {
        private static bool _in;
        private static float _enteredAt;

        /// <summary>Vrai quand un joueur local existe et que le monde est jouable.</summary>
        public static bool InWorld => _in;

        public static void Update()
        {
            bool exists, now;
            try
            {
                exists = LocalPlayer._instance != null && LocalPlayer.Transform != null && LocalPlayer.Vitals != null;
                // IsInWorld passe à faux quand l'inventaire est ouvert : une fois entré, l'existence du joueur suffit.
                now = exists && (_in || LocalPlayer.IsInWorld);
            }
            catch { now = false; }
            if (now == _in) { if (!now) _enteredAt = 0; return; }
            if (now)
            {
                // Laisse un instant au jeu pour finir d'initialiser le joueur.
                if (_enteredAt == 0) { _enteredAt = Time.unscaledTime; return; }
                if (Time.unscaledTime - _enteredAt < 1.5f) return;
                _in = true;
                Base.Clear();
                Log.Info("Partie détectée.");
                Reg.ReapplyAll();
            }
            else
            {
                _in = false; _enteredAt = 0;
                Base.Clear();
                Features.Movement.OnWorldExit();
                Pause.Forget();
                Log.Info("Partie quittée.");
            }
            Bridge.Send(new { t = "world", inWorld = _in });
        }

        public static Vector3 Pos => LocalPlayer.Transform.position;

        public static Camera Cam => LocalPlayer.MainCam != null ? LocalPlayer.MainCam : Camera.main;

        public static bool Multiplayer => BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer;

        public static Vector3 InFront(float d, float up = 0.5f)
        {
            var f = LocalPlayer.Transform.forward; f.y = 0; f.Normalize();
            return Pos + f * d + Vector3.up * up;
        }

        public static float Ground(float x, float z, float fallback)
        {
            var t = Terrain.activeTerrain;
            if (t == null) return fallback;
            return t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
        }

        /// <summary>
        /// Objets d'un type présents dans la partie. Coûte environ 90 ms au jeu :
        /// réservé aux actions ponctuelles, jamais à une option qui tourne en continu.
        /// </summary>
        public static List<T> Scan<T>() where T : Component
        {
            var r = new List<T>();
            var arr = UnityEngine.Object.FindObjectsOfType<T>();
            for (var i = 0; i < arr.Length; i++) if (arr[i] != null) r.Add(arr[i]);
            return r;
        }
    }

    /// <summary>Fiches de réglage du jeu (ScriptableObject), cherchées une fois puis gardées.</summary>
    public static class Sheets
    {
        private static readonly Dictionary<Type, (float at, List<UnityEngine.Object> l)> Cache = new();

        public static List<T> Of<T>() where T : UnityEngine.Object
        {
            var now = Time.unscaledTime;
            if (!Cache.TryGetValue(typeof(T), out var e) || (e.l.Count == 0 ? now - e.at > 10f : now - e.at > 300f) || e.l.Exists(o => o == null))
            {
                var arr = Resources.FindObjectsOfTypeAll<T>();
                var l = new List<UnityEngine.Object>();
                for (var i = 0; i < arr.Length; i++) if (arr[i] != null) l.Add(arr[i]);
                Cache[typeof(T)] = e = (now, l);
            }
            var r = new List<T>();
            foreach (var o in e.l) r.Add((T)o);
            return r;
        }
    }

    /// <summary>Objets ramassables autour du joueur, par la physique : instantané, sans fouiller la scène.</summary>
    public static class Pickups
    {
        private static int _mask;

        /// <summary>Repère une fois pour toutes sur quelles couches le jeu range ses objets.</summary>
        private static int Mask()
        {
            if (_mask != 0) return _mask;
            var arr = Resources.FindObjectsOfTypeAll<Sons.Gameplay.PickUp>();
            var count = new int[32];
            var total = 0;
            for (var i = 0; i < arr.Length; i++)
            {
                var p = arr[i];
                if (p == null || !p.gameObject.scene.IsValid()) continue;
                var c = p.GetComponentInChildren<Collider>(true);
                if (c == null) continue;
                count[c.gameObject.layer]++;
                total++;
            }
            for (var l = 0; l < 32; l++) if (count[l] > 0 && count[l] >= total / 100) _mask |= 1 << l;
            return _mask == 0 ? ~0 : _mask;
        }

        public static string Layers()
        {
            var s = "";
            var m = Mask();
            for (var l = 0; l < 32; l++) if ((m & (1 << l)) != 0) s += LayerMask.LayerToName(l) + "(" + l + ") ";
            return s;
        }

        public static List<Sons.Gameplay.PickUp> Near(Vector3 at, float radius)
        {
            var r = new List<Sons.Gameplay.PickUp>();
            var seen = new HashSet<IntPtr>();
            var hits = Physics.OverlapSphere(at, radius, Mask(), QueryTriggerInteraction.Collide);
            var me = LocalPlayer.Transform;
            for (var i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null) continue;
                var p = h.GetComponentInParent<Sons.Gameplay.PickUp>();
                if (p == null || !seen.Add(p.Pointer) || p.transform.IsChildOf(me)) continue;
                r.Add(p);
            }
            return r;
        }
    }

    /// <summary>Mémorise les valeurs d'origine du jeu pour pouvoir toujours y revenir.</summary>
    public static class Base
    {
        private static readonly Dictionary<string, float> World = new();
        private static readonly Dictionary<string, float> Assets = new();

        public static void Clear() => World.Clear();

        /// <summary>Valeur d'un objet propre à la partie (joueur, arme en main…), oubliée en quittant.</summary>
        public static float Of(string key, Func<float> read)
        {
            if (World.TryGetValue(key, out var v)) return v;
            if (World.Count > 6000) World.Clear();
            return World[key] = read();
        }

        /// <summary>
        /// Valeur d'une fiche partagée (objet, véhicule) : elle survit au retour au menu,
        /// donc sa valeur d'origine ne doit jamais être relue.
        /// </summary>
        public static float Keep(string key, Func<float> read)
            => Assets.TryGetValue(key, out var v) ? v : Assets[key] = read();

        public static bool Has(string key) => World.ContainsKey(key);
    }

    /// <summary>Met le jeu solo en pause quand le trainer passe devant (facultatif).</summary>
    public static class Pause
    {
        private static bool _paused;
        private static float _before = 1f;

        public static void Set(bool open)
        {
            var want = open && Options.PauseOnOpen && Game.InWorld && !Game.Multiplayer;
            if (want == _paused) return;
            if (want)
            {
                if (Time.timeScale < 0.001f) return; // déjà en pause (menu du jeu)
                _before = Time.timeScale;
                Time.timeScale = 0f;
                _paused = true;
            }
            else
            {
                _paused = false;
                if (Time.timeScale < 0.001f) Time.timeScale = _before;
            }
        }

        public static void Forget() { _paused = false; }
    }
}
