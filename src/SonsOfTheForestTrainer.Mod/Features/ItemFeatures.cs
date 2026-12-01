using System;
using System.Collections.Generic;
using SonsOfTheForestTrainer.Core;
using Sons.Crafting;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;

namespace SonsOfTheForestTrainer.Features
{
    public static class Items
    {
        public static void Register()
        {
            Reg.Act("items.list", _ => List(), menu: true);
            Reg.Act("items.counts", _ => Counts());

            Reg.Act("items.add", a =>
            {
                var id = a.Int("id"); var n = Math.Clamp(a.Int("n", 1), 1, 100000);
                var got = Add(id, n, true);
                return new { added = got, total = LocalPlayer.Inventory.AmountOf(id) };
            });
            Reg.Act("items.addMany", a =>
            {
                int ok = 0, full = 0;
                foreach (var o in a.Objs("list"))
                {
                    if (!ItemDatabaseManager.IsItemIdValid(o.Int("id"))) continue;
                    if (Add(o.Int("id"), Math.Max(1, o.Int("n", 1)), false) > 0) ok++; else full++;
                }
                return new { ok, full };
            });
            Reg.Act("items.remove", a =>
            {
                var id = a.Int("id"); var n = Math.Max(1, a.Int("n", 1));
                LocalPlayer.Inventory.RemoveItem(id, Math.Min(n, LocalPlayer.Inventory.AmountOf(id)), true);
                return new { total = LocalPlayer.Inventory.AmountOf(id) };
            });
            Reg.Act("items.equip", a =>
            {
                var id = a.Int("id");
                if (!LocalPlayer.Inventory.Owns(id)) Add(id, 1, true);
                if (!LocalPlayer.Inventory.TryEquip(id, false)) throw new UserError("Cet objet ne se prend pas en main.");
                return null;
            });
            Reg.Act("items.spawn", a =>
            {
                var id = a.Int("id"); var n = Math.Clamp(a.Int("n", 1), 1, 100);
                ConsoleCmd.Con()._spawnitem($"{id} {n}");
                return null;
            });
            Reg.Do("items.addAll", () => ConsoleCmd.Con()._addAllItems(""));
            Reg.Do("items.removeAll", () => ConsoleCmd.Con()._removeAllItems(null));
            Reg.Do("items.refill", () => ConsoleCmd.Con()._refillContainers(""));
            Reg.Act("items.fillOwned", _ =>
            {
                var inv = LocalPlayer.Inventory;
                var all = ItemDatabaseManager.Items;
                var n = 0;
                for (var i = 0; i < all.Count; i++)
                {
                    var it = all[i];
                    if (it == null || !inv.Owns(it.Id)) continue;
                    var space = inv.GetAvailableSpaceForItem(it.Id);
                    if (space <= 0 || space > 5000) continue;
                    inv.AddItem(it.Id, space, true);
                    n++;
                }
                return new { count = n };
            });

            Reg.Slider("stack", 1f, v =>
            {
                var all = ItemDatabaseManager.Items;
                var mgr = LocalPlayer.Inventory._itemInstanceManager;
                for (var i = 0; i < all.Count; i++)
                {
                    var it = all[i];
                    if (it == null || it.EachInstanceIsUnique) continue;
                    var b = (int)Base.Keep("max" + it.Id, () => it.MaxAmount);
                    // Les objets uniques (1 seul) ne sont pas touchés : ça casse leur emplacement.
                    if (b <= 1) continue;
                    var m = Math.Max(b, (int)Math.Min(1_000_000, b * v));
                    it.MaxAmount = m;
                    mgr?.SetItemMaxCount(it.Id, m);
                }
            });

            // Un consommable utilisé est aussitôt rendu.
            Reg.Toggle("infFood");
            SonsSdk.SdkEvents.OnItemConsumed.Subscribe(OnConsumed);

            // ── Ramassage ───────────────────────────────────────────
            Reg.Slider("magnetRadius", 4f);
            Reg.Toggle("magnet", tick: () => Collect(Reg.Val("magnetRadius"), 6), interval: 0.4f);
            Reg.Act("items.collect", a => new { count = Collect(a.Num("radius", 10), 200) });

            // ── Fabrication ─────────────────────────────────────────
            Reg.Slider("craftSpeed", 1f, CraftSpeed, CraftSpeed, 0.25f);

            Reg.Act("items.find", a => Find(a.Int("id")));
        }

        private static void CraftSpeed(float v)
        {
            var c = CraftingSystem.Instance;
            if (c == null) c = SonsSdk.GameState.CraftingSystem;
            if (c == null) return;
            var inc = Base.Of("craftInc", () => c._consecutiveItemCraftingSpeedIncrease);
            var max = Base.Of("craftMax", () => c._maxConsecutiveItemCraftingSpeed);
            var fast = v > 1.001f;
            c._consecutiveItemCraftingSpeedIncrease = fast ? v - 1f : inc;
            c._maxConsecutiveItemCraftingSpeed = fast ? Mathf.Max(max, v) : max;
            // Le jeu accélère les fabrications répétées : on fait compter la première comme une deuxième.
            if (fast && c._consecutiveCraftsOfTheSameItem < 1) c._consecutiveCraftsOfTheSameItem = 1;
        }

        private static void OnConsumed(ItemInstance it)
        {
            try
            {
                if (!Game.InWorld || it == null || !Reg.IsOn("infFood")) return;
                LocalPlayer.Inventory.AddItem(it._itemID, 1, true);
            }
            catch (Exception ex) { Log.Warn("Consommable : " + ex.Message); }
        }

        private static int Collect(float radius, int max)
        {
            var inv = LocalPlayer.Inventory;
            var n = 0;
            foreach (var p in Pickups.Near(Game.Pos + Vector3.up * 0.8f, radius))
            {
                if (n >= max) break;
                if (p._infinite || p.ForceDisabled || p.Used || p.IsBeingDestroyed() || !p.gameObject.activeInHierarchy) continue;
                if (!ItemDatabaseManager.TryFindItemById(p._itemId, out var it) || it == null || it.CanNotBeStored) continue;
                if (!inv.HasRoomFor(p._itemId, 1)) continue;
                p.Collect();
                n++;
            }
            return n;
        }

        private static int Add(int id, int n, bool strict)
        {
            if (!ItemDatabaseManager.IsItemIdValid(id)) throw new UserError($"Objet {id} inconnu dans cette version du jeu.");
            var inv = LocalPlayer.Inventory;
            var before = inv.AmountOf(id);
            var space = inv.GetAvailableSpaceForItem(id);
            if (space <= 0)
            {
                if (!strict) return 0;
                throw new UserError($"{Clean(Title(ItemDatabaseManager.ItemById(id)))} : tu en portes déjà le maximum.");
            }
            inv.AddItem(id, Math.Min(n, space), true);
            return Math.Max(0, inv.AmountOf(id) - before);
        }

        public static string Title(ItemData it)
        {
            if (it == null) return "?";
            try
            {
                var t = it.UiData?.GetTitleLocalized();
                if (!string.IsNullOrWhiteSpace(t)) return t;
                t = it.UiData?._title;
                if (!string.IsNullOrWhiteSpace(t)) return t;
            }
            catch { /* traduction absente */ }
            return it.Name;
        }

        public static string Clean(string s) => s.Replace("​", "").Trim();

        private static object List()
        {
            var r = new List<object>();
            var all = ItemDatabaseManager.Items;
            for (var i = 0; i < all.Count; i++)
            {
                var it = all[i];
                if (it == null) continue;
                r.Add(new
                {
                    id = it.Id,
                    key = it.Name,
                    name = Clean(Title(it)),
                    type = (int)it.Type,
                    max = (int)Base.Keep("max" + it.Id, () => it.MaxAmount),
                    noStore = it.CanNotBeStored,
                    icon = it.UiData?._icon != null
                });
            }
            return r;
        }

        private static Dictionary<string, int> Counts()
        {
            var d = new Dictionary<string, int>();
            var all = ItemDatabaseManager.Items;
            for (var i = 0; i < all.Count; i++)
            {
                var it = all[i];
                if (it == null) continue;
                var n = LocalPlayer.Inventory.AmountOf(it.Id);
                if (n > 0) d[it.Id.ToString()] = n;
            }
            return d;
        }

        /// <summary>Cherche les exemplaires d'un objet posés dans le monde, du plus proche au plus loin.</summary>
        private static object Find(int id)
        {
            var l = new List<(float d, Vector3 p, bool active)>();
            var arr = Resources.FindObjectsOfTypeAll<PickUp>();
            var me = Game.Pos;
            for (var i = 0; i < arr.Length; i++)
            {
                var p = arr[i];
                if (p == null || p._itemId != id) continue;
                var go = p.gameObject;
                if (!go.scene.IsValid() || p.transform.IsChildOf(LocalPlayer.Transform)) continue;
                var pos = p.transform.position;
                if (pos.sqrMagnitude < 25f) continue;
                l.Add((Vector3.Distance(me, pos), pos, go.activeInHierarchy));
            }
            l.Sort((x, y) => x.d.CompareTo(y.d));
            var r = new List<object>();
            foreach (var e in l)
            {
                r.Add(new { x = e.p.x, y = e.p.y, z = e.p.z, d = e.d, e.active });
                if (r.Count >= 60) break;
            }
            return new { count = l.Count, list = r };
        }
    }
}
