using System;
using System.Collections.Generic;
using Endnight.Utilities;
using SonsOfTheForestTrainer.Core;
using Sons.Ai.Vail;
using Sons.Areas;
using Sons.Gameplay;
using Sons.Gameplay.GPS;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Teleport
    {
        private static Vector3? _back;

        public static void To(Vector3 p)
        {
            _back = Game.Pos;
            Force(p);
        }

        private static void Force(Vector3 p)
        {
            LocalPlayer.CheckCaveForcedEnter(p, true);
            var rb = LocalPlayer.Rigidbody;
            if (rb != null && !rb.isKinematic) rb.velocity = Vector3.zero;
            Movement.SafeLanding();
            LocalPlayer.TeleportTo(p, LocalPlayer.Transform.rotation);
        }

        public static void Register()
        {
            Reg.Act("tp", a =>
            {
                float x = a.Num("x", float.NaN), z = a.Num("z", float.NaN);
                if (float.IsNaN(x) || float.IsNaN(z) || Mathf.Abs(x) > 4000f || Mathf.Abs(z) > 4000f) throw new UserError("Cette position est hors de la carte.");
                var y = a.Num("y", float.NaN);
                if (float.IsNaN(y)) y = Game.Ground(x, z, Game.Pos.y) + 1.2f;
                To(new Vector3(x, y, z));
                return null;
            });
            Reg.Do("tp.back", () =>
            {
                if (_back == null) throw new UserError("Aucune position précédente.");
                var p = _back.Value; _back = Game.Pos; Force(p);
            });
            Reg.Do("tp.look", () =>
            {
                var c = Game.Cam.transform;
                var hits = Physics.RaycastAll(c.position, c.forward, 3000f, ~0, QueryTriggerInteraction.Ignore);
                var root = LocalPlayer.Transform.root;
                var best = float.MaxValue; var point = Vector3.zero;
                for (var i = 0; i < hits.Length; i++)
                {
                    var t = hits[i].transform;
                    // Ignore le corps du joueur, ses objets en main et la caméra.
                    if (t == null || t.root == root || t.IsChildOf(LocalPlayer.Transform) || t.IsChildOf(c)) continue;
                    if (hits[i].distance < 2f || hits[i].distance >= best) continue;
                    best = hits[i].distance;
                    point = hits[i].point + hits[i].normal * 0.6f + Vector3.up * 0.6f;
                }
                if (best == float.MaxValue) throw new UserError("Rien à viser dans cette direction.");
                To(point);
            });
            Reg.Act("tp.step", a =>
            {
                var c = Game.Cam.transform;
                To(Game.Pos + c.forward * a.Num("d", 10) + Vector3.up * a.Num("up", 0));
                return null;
            });
            Reg.Do("tp.surface", () => { var p = Game.Pos; To(new Vector3(p.x, Game.Ground(p.x, p.z, p.y) + 1.5f, p.z)); });
            Reg.Act("tp.places", _ => Places());
            Reg.Act("tp.vehicles", _ => VehiclePlaces());
        }

        private static string Nick(string s) => s switch
        {
            "Luxury" => "luxe", "Food" => "nourriture", "Residential" => "résidentiel", "Entertainment" => "loisirs", _ => null
        };

        private static string Pretty(string s)
        {
            s = s.Replace("(Clone)", "").Replace('_', ' ').Trim();
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i]) && char.IsLower(s[i - 1])) sb.Append(' ');
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        /// <summary>Lieux découverts dans la partie elle-même : rien n'est codé en dur.</summary>
        private static object Places()
        {
            var r = new List<object>();
            void Add(string kind, string name, Vector3 p)
            {
                if (p.sqrMagnitude < 25f) return;
                r.Add(new { kind, name, x = p.x, y = p.y, z = p.z, d = Vector3.Distance(p, Game.Pos) });
            }

            var bunkers = new List<(string n, Vector3 p, string cave)>();
            var caves = CaveEntranceManager._caveSystems;
            if (caves != null)
                for (var i = 0; i < caves.Count; i++)
                {
                    var c = caves[i];
                    if (c == null || c._entrances == null) continue;
                    var n = c._areaId.ToString();
                    var fr = n.StartsWith("Cave") ? "Grotte " + n.Substring(4) : n.StartsWith("Bunker") ? "Bunker " + n.Substring(6) : n;
                    for (var k = 0; k < c._entrances.Count; k++)
                    {
                        var e = c._entrances[k];
                        if (e == null) continue;
                        var label = fr + (c._entrances.Count > 1 ? $", entrée {k + 1}" : "");
                        var ep = e.transform.position + Vector3.up * 0.5f;
                        if (n.StartsWith("Bunker")) bunkers.Add((label, ep, n.Substring(6)));
                        else Add("cave", label, ep);
                    }
                }

            foreach (var (poi, gp) in Poi())
            {
                var nm = Pretty(poi);
                // Un bunker est déjà listé par son entrée : on ajoute juste son surnom.
                if (nm.StartsWith("Bunker ") && Nick(nm.Substring(7)) is { } nick && bunkers.Count > 0)
                {
                    var near = -1; var nd = 400f;
                    for (var k = 0; k < bunkers.Count; k++)
                    {
                        var dd = Vector3.Distance(bunkers[k].p, gp);
                        if (dd < nd) { nd = dd; near = k; }
                    }
                    if (near >= 0)
                    {
                        var cave = bunkers[near].cave;
                        for (var k = 0; k < bunkers.Count; k++)
                            if (bunkers[k].cave == cave && !bunkers[k].n.Contains("("))
                                bunkers[k] = (bunkers[k].n.Replace("Bunker " + cave, $"Bunker {cave} ({nick})"), bunkers[k].p, cave);
                        continue;
                    }
                }
                if (nm is "Bunker A" or "Bunker B" or "Bunker C") continue;
                Add("poi", nm, gp);
            }

            foreach (var b in bunkers) Add("bunker", b.n, b.p);
            return r;
        }

        private static List<(string, Vector3)> _poi;
        /// <summary>Points d'intérêt fixes : cherchés une seule fois par session.</summary>
        private static List<(string, Vector3)> Poi()
        {
            if (_poi is { Count: > 0 }) return _poi;
            _poi = new List<(string, Vector3)>();
            var gps = Resources.FindObjectsOfTypeAll<GPSLocator>();
            for (var i = 0; i < gps.Length; i++)
            {
                var g = gps[i];
                if (g == null || !g.gameObject.scene.IsValid() || string.IsNullOrEmpty(g._pointOfInterestName)) continue;
                _poi.Add((g._pointOfInterestName, g.transform.position + Vector3.up));
            }
            return _poi;
        }

        private static object VehiclePlaces()
        {
            var r = new List<object>();
            void Add(string name, List<Vector3> l)
            {
                l.RemoveAll(p => p.sqrMagnitude < 25f);
                l.Sort((a, b) => Vector3.Distance(a, Game.Pos).CompareTo(Vector3.Distance(b, Game.Pos)));
                for (var i = 0; i < l.Count && i < 25; i++)
                    r.Add(new { kind = "vehicle", name = name + " " + (i + 1), x = l[i].x, y = l[i].y + 2f, z = l[i].z });
            }
            Add("Voiturette", Game.Scan<GolfCartController>().ConvertAll(c => c.transform.position));
            Add("Radeau", Game.Scan<RaftController>().ConvertAll(c => c.transform.position));
            return r;
        }
    }

    public static class Vehicles
    {
        /// <summary>Parcourt les fiches de réglage d'un type de véhicule.</summary>
        private static void Each<T>(Action<string, T> act) where T : UnityEngine.Object
        {
            foreach (var d in Sheets.Of<T>()) act(typeof(T).Name + d.GetInstanceID(), d);
        }

        public static void Register()
        {
            // Roue électrique (Knight V)
            Reg.Slider("kv.speed", 1f, v => Each<KnightVControlDefinition>((k, d) =>
            {
                d.MaxVelocity = Base.Keep(k + "v", () => d.MaxVelocity) * v;
                d.MaxForwardAcceleration = Base.Keep(k + "a", () => d.MaxForwardAcceleration) * v;
                d.MaxReverseAcceleration = Base.Keep(k + "r", () => d.MaxReverseAcceleration) * v;
            }));
            Reg.Slider("kv.jump", 1f, v => Each<KnightVControlDefinition>((k, d) => d.JumpForce = Base.Keep(k + "j", () => d.JumpForce) * v));
            Reg.Toggle("kv.battery", on => Each<KnightVControlDefinition>((k, d) =>
            {
                var a = Base.Keep(k + "p1", () => d.MinPowerUsage);
                var b = Base.Keep(k + "p2", () => d.MaxPowerUsage);
                d.MinPowerUsage = on ? 0 : a;
                d.MaxPowerUsage = on ? 0 : b;
            }));
            Reg.Toggle("kv.stable", on => Each<KnightVControlDefinition>((k, d) =>
            {
                var a = Base.Keep(k + "w1", () => d.WipeoutMinVelocity);
                var b = Base.Keep(k + "w2", () => d.FallWipeoutMinChangeInVelocity);
                var c = Base.Keep(k + "w3", () => d.CollisionWipeoutMinChangeInVelocity);
                var e = Base.Keep(k + "w4", () => d.FallDismountMinTime);
                d.WipeoutMinVelocity = on ? 9999 : a;
                d.FallWipeoutMinChangeInVelocity = on ? 9999 : b;
                d.CollisionWipeoutMinChangeInVelocity = on ? 9999 : c;
                d.FallDismountMinTime = on ? 9999 : e;
            }));

            // Voiturette
            Reg.Slider("cart.speed", 1f, v => Each<GolfCartControllerDefinition>((k, d) =>
            {
                d.TorqueCurveMultiplier = Base.Keep(k + "t", () => d.TorqueCurveMultiplier) * v;
                d.TorqueCurveBoostMultiplier = Base.Keep(k + "b", () => d.TorqueCurveBoostMultiplier) * v;
            }));
            Reg.Toggle("cart.battery", on => Each<GolfCartControllerDefinition>((k, d) =>
            {
                var a = Base.Keep(k + "p1", () => d.MinPowerUsage);
                var b = Base.Keep(k + "p2", () => d.MaxPowerUsage);
                d.MinPowerUsage = on ? 0 : a;
                d.MaxPowerUsage = on ? 0 : b;
            }));
            Reg.Do("cart.here", () =>
            {
                GolfCartController best = null; var bd = float.MaxValue;
                foreach (var c in Game.Scan<GolfCartController>())
                {
                    var d = Vector3.Distance(c.transform.position, Game.Pos);
                    if (d < bd) { bd = d; best = c; }
                }
                if (best == null) throw new UserError("Aucune voiturette chargée près d'ici. Fais-en apparaître une.");
                var p = Game.InFront(4f, 1.5f);
                var rb = best.GetComponentInChildren<Rigidbody>();
                best.transform.SetPositionAndRotation(p, Quaternion.Euler(0, LocalPlayer.Transform.eulerAngles.y + 90f, 0));
                if (rb != null) { rb.position = p; if (!rb.isKinematic) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } }
            });

            // Deltaplane
            Reg.Slider("glider.speed", 1f, v => Each<HangGliderSettings>((k, d) =>
                d.ConstantForwardForce = Base.Keep(k + "f", () => d.ConstantForwardForce) * v));
            Reg.Slider("glider.lift", 1f, v => Each<HangGliderSettings>((k, d) =>
            {
                // Plus de portance = moins de force vers le bas.
                d.ConstantDownForce = Base.Keep(k + "c", () => d.ConstantDownForce) / Mathf.Max(0.1f, v);
                d.UpPitchDownForce = Base.Keep(k + "u", () => d.UpPitchDownForce) / Mathf.Max(0.1f, v);
                d.InitialUplift = Base.Keep(k + "i", () => d.InitialUplift) * v;
            }));

            // Radeau, traîneau, tyrolienne
            Reg.Slider("raft.speed", 1f, v => Each<RaftControllerDefinition>((k, d) =>
            {
                d.ForwardForce = Base.Keep(k + "f", () => d.ForwardForce) * v;
                d.TurnForce = Base.Keep(k + "t", () => d.TurnForce) * Mathf.Sqrt(v);
                d.VelocityClampXZ = Base.Keep(k + "c", () => d.VelocityClampXZ) * v;
            }));
            Reg.Slider("sled.speed", 1f, v => Each<LogSledControllerDefinition>((k, d) =>
            {
                d.InputMoveSpeed = Base.Keep(k + "m", () => d.InputMoveSpeed) * v;
                var full = Base.Keep(k + "s", () => d.StorageFullMoveSpeedMultiplier);
                d.StorageFullMoveSpeedMultiplier = v > 1.01f ? Mathf.Max(full, 1f) : full;
            }));
            Reg.Slider("zip.speed", 1f, Zip, Zip, 3f);

            Reg.Act("prefab.list", _ =>
            {
                var r = new List<string>();
                var l = Sons.Prefabs.PrefabManager._instance?._definitions;
                if (l != null) for (var i = 0; i < l.Count; i++) if (l[i] != null) r.Add(l[i]._id);
                return r;
            });
            Reg.Act("prefab.spawn", a =>
            {
                var pm = Sons.Prefabs.PrefabManager._instance;
                if (pm == null) throw new UserError("Gestionnaire de modèles non chargé.");
                if (!pm.TryCreateInstance(a.Str("id"), Game.InFront(a.Num("dist", 5), 1f), out var go) || go == null)
                    throw new UserError("Le jeu a refusé de créer cet objet ici.");
                return null;
            });
        }

        private static void Zip(float v)
        {
            var l = Sons.Gameplay.ZipLines.ZipLineManager._instance?._ziplines;
            if (l == null) return;
            for (var i = 0; i < l.Count; i++)
            {
                var z = l[i];
                if (z == null) continue;
                var k = "zip" + z.GetInstanceID();
                z._maxVelocity = Base.Of(k + "v", () => z._maxVelocity) * v;
                z._accelerationForce = Base.Of(k + "a", () => z._accelerationForce) * v;
                z._initialForceAtConnection = Base.Of(k + "i", () => z._initialForceAtConnection) * v;
            }
        }
    }
}
