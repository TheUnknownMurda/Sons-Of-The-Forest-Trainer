using System;
using SonsOfTheForestTrainer.Core;
using Sons.Settings;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Player
    {
        private static Vitals V => LocalPlayer.Vitals;
        private static PlayerStats S => LocalPlayer.Stats;

        public static void Register()
        {
            // ── Santé ───────────────────────────────────────────────
            Reg.Toggle("god",
                on => { if (Cheats.Overrides != null) Cheats.Overrides.GodMode = on; },
                () =>
                {
                    if (Cheats.Overrides != null) Cheats.Overrides.GodMode = true;
                    var max = V.GetMaxHealth();
                    if (V.GetHealth() < max) V.SetHealth(max);
                });
            Reg.Toggle("healthy", tick: () => { if (V.IsSick) V.CureSickness(1000f); }, interval: 1f);
            Reg.Toggle("nofire", tick: () => { if (S.IsBurning) S.StopBurning(); }, interval: 0.1f);
            Reg.Toggle("noblood", tick: () => { if (S.IsBloody) S.GotCleanReal(); }, interval: 1f);
            Reg.Toggle("armor", tick: () =>
            {
                var list = S.ArmourSystem?._armourSlotData;
                if (list == null) return;
                for (var i = 0; i < list.Count; i++)
                {
                    var slot = list[i];
                    if (slot == null || slot.ArmourPiece == null) continue;
                    // On mémorise le meilleur niveau vu pour chaque pièce et on l'y maintient.
                    var best = Base.Of("armor" + i + ":" + slot.ArmourPiece.Pointer, () => slot.RemainingArmourpoints);
                    if (slot.RemainingArmourpoints < best) slot.RemainingArmourpoints = best;
                }
            }, interval: 0.1f);
            Reg.Toggle("noFinalDeath", on => PlayerStats.SetBlockPlayerFinalDeath(on));
            Reg.Toggle("respawnHere", on => S.SetInstantRespawnHere(on));

            Reg.Do("heal", () =>
            {
                V.SetFullHealth();
                V.SetFullStamina();
                V.SetFullVitality();
                V.SetFullRest();
                V.SetFullness(V.Fullness.GetMax());
                V.SetHydration(V.Hydration.GetMax());
                V.CureSickness(1000f);
                S.StopBurning();
            });
            Reg.Do("clean", () => { S.GotCleanReal(); S.ClearSkunkSmell(); });
            Reg.Do("revive", () => ConsoleCmd.Con()._revivelocalplayer(null));
            Reg.Do("suicide", () => { Reg.Force("god", false); ConsoleCmd.Con()._killlocalplayer(null); });

            // ── Besoins ─────────────────────────────────────────────
            Reg.Toggle("stamina",
                on => { if (Cheats.Overrides != null) Cheats.Overrides.InfiniteEnergy = on; },
                () => V.SetStamina(V.Stamina.GetMax()));
            Reg.Toggle("hunger", tick: () => V.SetFullness(V.Fullness.GetMax()), interval: 0.5f);
            Reg.Toggle("thirst", tick: () => V.SetHydration(V.Hydration.GetMax()), interval: 0.5f);
            Reg.Toggle("rest", tick: () => V.SetRest(V.Rested.GetMax()), interval: 0.5f);
            Reg.Toggle("warm", tick: () =>
            {
                S._bodyTemperature = 37f;
                S._currentWetness = 0f;
                S.IsFreezing = false;
                V.SetIsCold(false);
                V.SetColdFactor(0f);
            });
            Reg.Toggle("breath", tick: () =>
            {
                var b = V.LungBreathing;
                if (b == null) return;
                b.CurrentLungAir = b.MaxLungAirCapacityFinal;
                b.CurrentRebreatherAir = b.MaxRebreatherAirCapacity;
            });
            Reg.Do("sleepReset", () => ConsoleCmd.Con()._sleepCooldown("0"));
            Reg.Act("strength", a =>
            {
                // La fonction du jeu arrondit un niveau en dessous.
                var lvl = Mathf.Clamp(a.Int("level", 100), 1, 100);
                V.SetStrengthLevel((lvl + 1).ToString());
                return new { level = lvl };
            });
        }
    }

    public static class Movement
    {
        private static bool _flying;
        private static bool _wasKinematic;
        private static float _safeUntil;

        private static FirstPersonCharacter F => LocalPlayer.FpCharacter;

        public static void Register()
        {
            Reg.Slider("speed", 1f, ApplySpeed, ApplySpeed, 0.25f);
            Reg.Slider("swim", 1f, ApplySwim, ApplySwim, 0.25f);
            Reg.Slider("jump", 1f, ApplyJump, ApplyJump, 0.25f);
            Reg.Slider("gravity", 1f, ApplyGravity, ApplyGravity, 0.25f);
            Reg.Slider("flySpeed", 12f);
            Reg.Toggle("fly", on => { if (on) StartFly(); else StopFly(); }, TickFly);
            Reg.Toggle("ghost", on => Sons.Ai.Vail.VailActorManager.SetGhostPlayer(on));
            Reg.Toggle("nofall", on => SetFall(on || Time.unscaledTime < _safeUntil), () => SetFall(true));
            Reg.Toggle("infiniteJump", tick: () =>
            {
                if (_flying || Typing || !Input.GetKeyDown(KeyCode.Space)) return;
                var rb = LocalPlayer.Rigidbody;
                if (rb == null || F.Grounded || LocalPlayer.InWater) return;
                var v = rb.velocity;
                v.y = Mathf.Sqrt(2f * Mathf.Abs(F.gravity) * Mathf.Max(0.5f, F._jumpHeight));
                rb.velocity = v;
            });
        }

        private static bool Typing => !Application.isFocused || SonsSdk.GameState.IsInConsole || LocalPlayer.IsInInventory;

        private static void SetFall(bool safe)
        {
            var f = F;
            var b = Base.Of("fallDmg", () => f._baseFallDamage);
            f._baseFallDamage = safe ? 0f : b;
            f._allowFallDamage = !safe;
        }

        private static void ApplyJump(float m) { var f = F; f._jumpHeight = Base.Of("jump", () => f._jumpHeight) * m; }
        private static void ApplyGravity(float m) { var f = F; f.gravity = Base.Of("grav", () => f.gravity) * m; }

        private static void ApplySpeed(float m)
        {
            var f = F;
            f._walkSpeed = Base.Of("walk", () => f._walkSpeed) * m;
            f._runSpeed = Base.Of("run", () => f._runSpeed) * m;
            f._strafeSpeed = Base.Of("strafe", () => f._strafeSpeed) * m;
            f._crouchSpeed = Base.Of("crouch", () => f._crouchSpeed) * m;
            f.maximumVelocity = Base.Of("maxv", () => f.maximumVelocity) * Mathf.Max(1f, m);
            f.maxVelocityChange = Base.Of("maxvc", () => f.maxVelocityChange) * Mathf.Max(1f, m);
        }

        private static void ApplySwim(float m)
        {
            var f = F;
            f._swimSpeed = Base.Of("swim", () => f._swimSpeed) * m;
            f._maxSwimVelocity = Base.Of("swimMax", () => f._maxSwimVelocity) * Mathf.Max(1f, m);
            f.maxDiveVelocity = Base.Of("dive", () => f.maxDiveVelocity) * Mathf.Max(1f, m);
        }

        private static void StartFly()
        {
            if (_flying) return;
            var rb = LocalPlayer.Rigidbody;
            if (rb == null) return;
            _flying = true;
            _wasKinematic = rb.isKinematic;
            if (!rb.isKinematic) rb.velocity = Vector3.zero;
            rb.isKinematic = true;
            F.SetPrimaryCollider(false);
            F.enabled = false;
        }

        private static void StopFly()
        {
            if (!_flying) return;
            _flying = false;
            var rb = LocalPlayer.Rigidbody;
            F.enabled = true;
            F.SetPrimaryCollider(true);
            if (rb != null)
            {
                rb.isKinematic = _wasKinematic;
                if (!rb.isKinematic) rb.velocity = Vector3.zero;
            }
            SafeLanding();
        }

        /// <summary>Sorti du vol ou téléporté en hauteur : la chute qui suit ne fait pas mal.</summary>
        public static void SafeLanding()
        {
            _safeUntil = Time.unscaledTime + 10f;
            SetFall(true);
        }

        private static void TickFly()
        {
            if (!_flying) { StartFly(); if (!_flying) return; }
            var rb = LocalPlayer.Rigidbody;
            if (rb != null && !rb.isKinematic) rb.isKinematic = true;
            if (F.enabled) F.enabled = false;
            if (Typing) return;
            var cam = Game.Cam.transform;
            var d = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) d += cam.forward;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) d -= cam.forward;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) d += cam.right;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) d -= cam.right;
            if (Input.GetKey(KeyCode.Space)) d += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) d -= Vector3.up;
            if (d.sqrMagnitude < 0.001f) return;
            var sp = Reg.Val("flySpeed") * (Input.GetKey(KeyCode.LeftShift) ? 3f : 1f);
            var p = LocalPlayer.Transform.position + d.normalized * (sp * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            LocalPlayer.Transform.position = p;
            if (rb != null) rb.position = p;
        }

        /// <summary>Remet les dégâts de chute une fois la protection d'atterrissage écoulée.</summary>
        public static void Update()
        {
            if (_safeUntil == 0 || Time.unscaledTime < _safeUntil) return;
            _safeUntil = 0;
            if (!Reg.IsOn("nofall")) SetFall(false);
        }

        public static void OnWorldExit() { _flying = false; _safeUntil = 0; }
    }
}
