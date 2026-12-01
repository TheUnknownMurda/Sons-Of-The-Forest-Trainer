using System;
using System.Collections.Generic;
using SonsOfTheForestTrainer.Core;
using Sons.Ai.Vail;
using Sons.Characters;
using Sons.StatSystem;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Ai
    {
        public static VailWorldSimulation Sim()
        {
            if (!VailWorldSimulation.TryGetInstance(out var s) || s == null) throw new UserError("La simulation des créatures n'est pas chargée.");
            return s;
        }

        public static bool IsCompanion(VailActorTypeId t) => t is VailActorTypeId.Robby or VailActorTypeId.Virginia or VailActorTypeId.PlayerRobby;
        private static bool Protected(VailActorTypeId t) => IsCompanion(t) || t is VailActorTypeId.Helicopter or VailActorTypeId.Timmy;

        public static string Kind(VailActorTypeId t, VailActorClassId c)
        {
            if (IsCompanion(t)) return "friend";
            return c switch
            {
                VailActorClassId.Cannibal => "cannibal",
                VailActorClassId.Creepy => "creepy",
                VailActorClassId.Animal => "animal",
                _ => "other"
            };
        }

        public static List<VailActor> Around(float radius, string kind)
        {
            var r = new List<VailActor>();
            var l = VailActorManager._instance?._activeActors;
            if (l == null) return r;
            var me = Game.Pos;
            for (var i = 0; i < l.Count; i++)
            {
                var a = l[i];
                if (a == null || Protected(a.TypeId) || a.IsDead()) continue;
                if (Vector3.Distance(a.transform.position, me) > radius) continue;
                var k = Kind(a.TypeId, a.ClassId);
                if (kind == "all" ? k is "cannibal" or "creepy" or "animal" : kind == "enemy" ? k is "cannibal" or "creepy" : k == kind) r.Add(a);
            }
            return r;
        }

        public static void Register()
        {
            Reg.Toggle("aiFreeze", on => VailWorldSimulation.SetPaused(on));
            Reg.Toggle("noAnimals", on => VailWorldSimulation.SetAnimalsEnabled(!on));
            Reg.Toggle("enemyGod", on => DamageDebugManager.SetEnemyGodMode(on));
            Reg.Slider("aiSpeed", 1f, v => VailActorManager.DebugSetAnimSpeed(v));
            Reg.Slider("aiAnger", 0f, v => { if (v <= 0.001f) VailWorldSimulation._debugForceAnger = false; else VailWorldSimulation.DebugForceAngerLevel(v); });
            Reg.Slider("aiArmor", 0f, v => { if (v <= 0.001f) VailWorldSimulation._debugForceArmor = false; else VailWorldSimulation.DebugForceArmorLevel(v); });

            // Tue automatiquement tout ennemi qui entre dans le rayon.
            Reg.Slider("auraRadius", 15f);
            Reg.Toggle("aura", tick: () =>
            {
                foreach (var a in Around(Reg.Val("auraRadius"), "enemy")) VailActorManager._instance.KillActor(a);
            }, interval: 0.35f);

            // Un coup suffit : toute créature blessée meurt.
            Reg.Toggle("oneHitKill", tick: () =>
            {
                foreach (var a in Around(80f, "all"))
                {
                    var h = Health(a);
                    if (h == null) continue;
                    var cur = h._currentValue;
                    var seen = Base.Of("hp" + a.Pointer + ":" + (a._worldSimActor?._uniqueId ?? 0), () => cur);
                    if (cur < seen - 0.5f) VailActorManager._instance.KillActor(a);
                }
            }, interval: 0.1f);

            Reg.Act("ai.kill", a =>
            {
                var l = Around(a.Num("radius", 30), a.Str("kind", "enemy"));
                foreach (var x in l) VailActorManager._instance.KillActor(x);
                return new { count = l.Count };
            });
            Reg.Act("ai.burn", a =>
            {
                VailActorManager._instance.IgniteActorsInRadius(Game.Pos, a.Num("radius", 20), 10f, false);
                return null;
            });
            Reg.Act("ai.shock", a => { VailActorManager._instance.ShockActorsInRadius(Game.Pos, a.Num("radius", 20), 8f); return null; });
            Reg.Act("ai.remove", a =>
            {
                var k = a.Str("kind", "cannibal");
                VailActorManager.RemoveActors(k switch
                {
                    "cannibal" => VailActorClassId.Cannibal,
                    "creepy" => VailActorClassId.Creepy,
                    "animal" => VailActorClassId.Animal,
                    _ => throw new UserError("Type inconnu.")
                });
                return null;
            });
            Reg.Do("ai.clearDead", () => VailActorManager.RemoveDeadBodies());

            Reg.Act("ai.types", (Args _) =>
            {
                var r = new List<object>();
                foreach (VailActorTypeId id in Enum.GetValues(typeof(VailActorTypeId)))
                {
                    if (id is VailActorTypeId.None or VailActorTypeId.Slug_Deprecated or VailActorTypeId.SpongeTest or VailActorTypeId.Helicopter or VailActorTypeId.PlayerRobby or VailActorTypeId.Timmy || IsCompanion(id)) continue;
                    VailActor p = null;
                    try { p = Sim().GetPrefabForActorType(id); } catch { }
                    if (p == null) continue;
                    r.Add(new { id = (int)id, name = Names.Actor(id), kind = Kind(id, p.ClassId) });
                }
                return r;
            });
            Reg.Act("ai.spawn", a =>
            {
                var id = (VailActorTypeId)a.Int("id");
                var n = Math.Clamp(a.Int("n", 1), 1, 30);
                var dist = Mathf.Clamp(a.Num("dist", 8), 2, 60);
                var ok = 0;
                for (var i = 0; i < n; i++)
                {
                    var ang = n == 1 ? 0 : (i / (float)n - 0.5f) * 100f;
                    var f = LocalPlayer.Transform.forward; f.y = 0; f.Normalize();
                    var p = Game.Pos + Quaternion.Euler(0, ang, 0) * f * dist;
                    if (!LocalPlayer.IsInCaves) p.y = Mathf.Max(Game.Ground(p.x, p.z, p.y), p.y - 6f) + 0.2f;
                    if (SonsSdk.ActorTools.Spawn(id, p) != null) ok++;
                }
                return new { count = ok };
            });

            Reg.Act("event.run", a =>
            {
                if (!Events().DebugRunEvent(a.Str("e"))) throw new UserError("Le jeu a refusé cet événement ici.");
                return null;
            });
            Reg.Do("event.creepy", () => VailWorldEvents.RunCreepyAttack(LocalPlayer.Transform, false));
            Reg.Do("event.retreat", () => Events().ForceRetreat());
            Reg.Do("event.clear", () => Events().ClearEvents());
            Reg.Act("event.list", _ =>
            {
                var d = Events().GetWorldEventData();
                var r = new List<string>();
                void Add(Il2CppSystem.Collections.Generic.List<VailWorldEventData.SearchPartyEvent> l)
                {
                    if (l == null) return;
                    for (var i = 0; i < l.Count; i++) if (l[i] != null && !string.IsNullOrEmpty(l[i].name)) r.Add(l[i].name);
                }
                Add(d.SearchPartyEvents); Add(d.CreepyAttackEvents); Add(d.AnimalEvents);
                return r;
            });
        }

        private static VailWorldEvents Events()
        {
            var e = VailWorldEvents._instance;
            if (e == null) throw new UserError("Les événements du monde ne sont pas chargés.");
            return e;
        }

        public static Stat Health(VailActor a) => FindStat(a._worldSimActor?.StatManager, "health");

        public static Stat FindStat(StatsManager m, string name)
        {
            var l = m?._stats;
            if (l == null) return null;
            for (var i = 0; i < l.Count; i++)
            {
                var s = l[i];
                if (s == null) continue;
                if (s.GetIl2CppType().Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }
    }

    public static class Companions
    {
        private static (WorldSimActor sim, VailActor actor, VailActorTypeId type) Get(string who)
        {
            var kelvin = who != "virginia";
            var sim = kelvin ? Ai.Sim().FindRobbyActor() : Ai.Sim().FindVirginiaActor();
            if (sim == null) throw new UserError(kelvin ? "Kelvin n'est pas dans cette partie. Tu peux en créer un." : "Virginia n'est pas dans cette partie. Tu peux en créer une.");
            var t = kelvin ? VailActorTypeId.Robby : VailActorTypeId.Virginia;
            return (sim, VailActorManager.FindActiveActor(sim), t);
        }

        private static void Max(WorldSimActor w, params string[] names)
        {
            foreach (var n in names)
            {
                var s = Ai.FindStat(w.StatManager, n);
                if (s != null) s.SetCurrentValue(s.GetMax());
            }
        }
        private static void Min(WorldSimActor w, params string[] names)
        {
            foreach (var n in names)
            {
                var s = Ai.FindStat(w.StatManager, n);
                if (s != null) s.SetCurrentValue(s.GetMin());
            }
        }

        private static readonly string[] Needs = { "Health", "Energy", "Fullness", "Hydration", "Rested", "Morale" };

        private static void Heal(string who)
        {
            var (sim, actor, _) = Get(who);
            Max(sim, Needs);
            Min(sim, "Fear");
            if (who != "virginia") Min(sim, "Anger");
            if (actor != null && actor.IsDead()) actor.Revive();
        }

        public static void Register()
        {
            foreach (var w in new[] { "kelvin", "virginia" })
            {
                var who = w;
                Reg.Toggle(who + ".god", tick: () =>
                {
                    var sim = who == "kelvin" ? Ai.Sim().FindRobbyActor() : Ai.Sim().FindVirginiaActor();
                    if (sim != null && !sim.IsDead()) Max(sim, "Health");
                }, interval: 0.1f);
                Reg.Toggle(who + ".needs", tick: () =>
                {
                    var sim = who == "kelvin" ? Ai.Sim().FindRobbyActor() : Ai.Sim().FindVirginiaActor();
                    if (sim == null) return;
                    Max(sim, "Energy", "Fullness", "Hydration", "Rested", "Morale");
                    Min(sim, "Fear");
                }, interval: 1f);
                Reg.Do(who + ".heal", () => Heal(who));
                Reg.Do(who + ".revive", () =>
                {
                    var (sim, actor, type) = Get(who);
                    if (!sim.IsDead()) { Max(sim, Needs); throw new UserError(who == "kelvin" ? "Kelvin est déjà en vie." : "Virginia est déjà en vie."); }
                    if (actor != null) actor.Revive();
                    else VailWorldSimulation.SpawnCompanion(type, Game.InFront(3), Quaternion.identity, who == "virginia" ? 100f : 0f); // corps trop loin
                    Max(sim, Needs);
                });
                Reg.Do(who + ".here", () =>
                {
                    var (sim, actor, _) = Get(who);
                    var p = Game.InFront(2.5f, 0.2f);
                    if (!LocalPlayer.IsInCaves) p.y = Mathf.Max(p.y - 2f, Game.Ground(p.x, p.z, p.y));
                    Move(sim, actor, p);
                });
                Reg.Do(who + ".goto", () =>
                {
                    var (sim, actor, _) = Get(who);
                    Teleport.To(actor != null ? actor.transform.position : sim.Position());
                });
                Reg.Do(who + ".spawn", () =>
                {
                    var cm = SonsSdk.GameManagers.GetCharacterManager();
                    if (cm == null) throw new UserError("Gestionnaire de personnages non chargé.");
                    cm.DebugAddCharacter(who == "kelvin" ? "robby 1" : "virginia 1");
                });
                Reg.Act(who + ".stats", _ =>
                {
                    var (sim, actor, _) = Get(who);
                    var d = new Dictionary<string, object>();
                    var l = sim.StatManager?._stats;
                    if (l != null)
                        for (var i = 0; i < l.Count; i++)
                            if (l[i] != null) d[l[i].GetIl2CppType().Name] = new { v = l[i]._currentValue, min = l[i].GetMin(), max = l[i].GetMax() };
                    var at = actor != null ? actor.transform.position : sim.Position();
                    return new { dead = sim.IsDead(), d = Vector3.Distance(at, Game.Pos), stats = d };
                });
            }

            Reg.Act("virginia.love", a =>
            {
                Ai.Sim().AddVirginiaSentiment(LocalPlayer.PlayerStimuli, a.Num("v", 100));
                return null;
            });
            Reg.Do("virginia.visit", () =>
            {
                var e = VailWorldEvents._instance;
                if (e == null) throw new UserError("Les événements du monde ne sont pas chargés.");
                e.DebugVirginiaVisit(0);
            });
        }

        public static void Move(WorldSimActor sim, VailActor actor, Vector3 p)
        {
            if (actor != null)
            {
                actor.SetPositionAndRotation(p, actor.transform.rotation, true);
                actor.SnapToNavMesh(p);
            }
            sim.SetPosition(p);
            sim.SetAreaMask(Sons.Areas.CaveEntranceManager.CurrentAreaMask);
        }
    }
}
