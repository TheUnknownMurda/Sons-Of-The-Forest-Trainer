using System;
using System.Collections.Generic;
using SonsOfTheForestTrainer.Core;
using Sons.Gameplay;
using Sons.Items;
using Sons.Items.Core;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Weapons
    {
        private static GameObject RightGo => LocalPlayer.Inventory?.RightHandItem?.ItemObject;
        private static GameObject LeftGo => LocalPlayer.Inventory?.LeftHandItem?.ItemObject;

        private static RangedWeaponController HeldController()
        {
            var go = RightGo;
            return go == null ? null : go.GetComponentInChildren<RangedWeaponController>(true);
        }

        public static RangedWeapon HeldWeapon()
        {
            var c = HeldController();
            if (c != null) return c.GetRangedWeapon();
            var go = RightGo;
            return go == null ? null : go.GetComponentInChildren<RangedWeapon>(true);
        }

        public static void Register()
        {
            // ── Tir ─────────────────────────────────────────────────
            Reg.Toggle("ammo", tick: () =>
            {
                var a = HeldWeapon()?.GetAmmo();
                if (a == null) return;
                var cap = a.GetCapacity();
                if (cap > 0 && a.GetRemainingAmmo() < cap) a.AddAmmo(cap - a.GetRemainingAmmo());
            }, interval: 0.05f);

            Reg.Toggle("rapid", on => { if (!on) RestoreFireDelay(); }, () =>
            {
                var c = HeldController();
                if (c == null) return;
                Base.Of("fd" + c.Pointer, () => c._fireDelay);
                if (_lastController != null && _lastController.Pointer != c.Pointer) RestoreFireDelay();
                _lastController = c;
                c._fireDelay = 0.02f;
                c._nextFireDelay = Mathf.Min(c._nextFireDelay, 0.02f);
                c._waitForEndOfAttack = false;
            }, 0.05f);

            Reg.Slider("gun", 1f, v => EachAmmo((k, a, p) => p.muzzleDamage = Base.Keep(k + "md", () => p.muzzleDamage) * v));
            Reg.Slider("blast", 1f, v => EachAmmo((k, a, p) => p._explosionDamage = Base.Keep(k + "ex", () => p._explosionDamage) * v));
            Reg.Slider("bulletSpeed", 1f, v => EachAmmo((k, a, p) =>
            {
                p.maxSpeed = Base.Keep(k + "sp", () => p.maxSpeed) * v;
                p.precalculateDrag();
            }));
            Reg.Toggle("tight", on => EachAmmo((k, a, p) =>
            {
                var b = Base.Keep(k + "cone", () => a.ScatterShotConeAngleDegrees);
                a.ScatterShotConeAngleDegrees = on ? b * 0.1f : b;
            }));
            Reg.Toggle("trails", v => ConsoleCmd.Con()._showProjectileTrails(v ? "on" : "off"));

            // ── Mêlée ───────────────────────────────────────────────
            Reg.Slider("melee", 1f, v => EachMelee((k, m) =>
            {
                m.Damage = Base.Keep(k + "d", () => m.Damage) * v;
                m.GroundSmashDamage = Base.Keep(k + "g", () => m.GroundSmashDamage) * v;
                m.ChargeAttackDamage = Base.Keep(k + "c", () => m.ChargeAttackDamage) * v;
            }));
            Reg.Slider("swing", 1f, v => EachMelee((k, m) =>
            {
                m.SwingSpeed = Base.Keep(k + "s", () => m.SwingSpeed) * v;
                m.SwingSpeedTired = Base.Keep(k + "st", () => m.SwingSpeedTired) * v;
            }));
            Reg.Toggle("freeSwing", on => EachMelee((k, m) =>
            {
                var a = Base.Keep(k + "sc", () => m.StaminaCost);
                var b = Base.Keep(k + "gs", () => m.GroundSmashStamina);
                var c = Base.Keep(k + "cs", () => m.ChargeAttackStamina);
                m.StaminaCost = on ? 0 : a;
                m.GroundSmashStamina = on ? 0 : b;
                m.ChargeAttackStamina = on ? 0 : c;
            }));
            Reg.Toggle("dismember", on => EachMelee((k, m) =>
            {
                var b = Base.Keep(k + "dm", () => m.Dismember);
                m.Dismember = on ? Mathf.Max(b, 100f) : b;
            }));
            Reg.Toggle("block", on => EachMelee((k, m) =>
            {
                var b = Base.Keep(k + "bl", () => m.BlockDamagePercent);
                m.BlockDamagePercent = on ? 0f : b;
            }));

            // ── Divers ──────────────────────────────────────────────
            Reg.Toggle("oneHitTree", on =>
            {
                Construction.ConstructionManager.ApplyOneHitTreeCuttingSetting(on);
                if (Sons.Settings.Cheats.Overrides != null) Sons.Settings.Cheats.Overrides.OneHitTreeCutting = on;
            }, () => { if (Sons.Settings.Cheats.Overrides != null) Sons.Settings.Cheats.Overrides.OneHitTreeCutting = true; }, 1f);

            // Lampe, tronçonneuse, bâton paralysant, lunettes : la charge ne descend plus.
            Reg.Toggle("batteries", tick: () =>
            {
                Hold(RightGo);
                Hold(LeftGo);
                Full(LocalPlayer.Transform.GetComponentInChildren<NightVisionGogglesItemController>()?._powerCapacity);
            }, interval: 0.5f);
        }

        private static void Hold(GameObject go)
        {
            if (go == null) return;
            Full(go.GetComponentInChildren<FlashlightController>(true)?._powerCapacity);
            Full(go.GetComponentInChildren<ChainsawWeaponController>(true)?._fuelCapacity);
            Full(go.GetComponentInChildren<TaserStickWeaponController>(true)?._powerCapacity);
        }

        /// <summary>La charge affichée n'est qu'une copie : la vraie est dans le module de l'objet.</summary>
        private static void Full(Sons.Inventory.VolumeContainerItemInstanceModule m)
        {
            if (m != null && m.MaxVolume > 0 && m.CurrentVolume < m.MaxVolume) m.CurrentVolume = m.MaxVolume;
        }

        private static RangedWeaponController _lastController;

        private static void RestoreFireDelay()
        {
            var c = _lastController;
            _lastController = null;
            if (c == null) return;
            var k = "fd" + c.Pointer;
            if (Base.Has(k)) c._fireDelay = Base.Of(k, () => 0.2f);
        }

        private static void EachMelee(Action<string, MeleeWeaponData> act)
        {
            var items = ItemDatabaseManager.Items;
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it == null || !it.IsMeleeWeaponType()) continue;
                var m = it.MeleeWeaponData;
                if (m != null) act("mw" + it.Id, m);
            }
        }

        private static void EachAmmo(Action<string, AmmoProperties, ProjectileInfo> act)
        {
            var items = ItemDatabaseManager.Items;
            var seen = new HashSet<IntPtr>();
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var ap = it == null ? null : it.Ammo;
                if (ap == null || ap.ProjectileInfo == null || !seen.Add(ap.Pointer)) continue;
                act("am" + it.Id, ap, ap.ProjectileInfo);
            }
        }
    }
}
