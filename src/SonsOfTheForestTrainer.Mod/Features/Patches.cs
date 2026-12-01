using System;
using HarmonyLib;
using SonsOfTheForestTrainer.Core;

namespace SonsOfTheForestTrainer.Features
{
    /// <summary>
    /// Les rares fonctions du jeu qu'on intercepte. Chacune est indépendante :
    /// si une mise à jour du jeu en supprime une, seule l'option liée devient indisponible.
    /// </summary>
    public static class Patches
    {
        public static void Apply(HarmonyLib.Harmony h)
        {
            Skip(h, "solidBuild", typeof(Construction.StructureDestructionManager), "DamageInternal", nameof(NoStructureDamage));
            Skip(h, "noKnockdown", typeof(PlayerAnimatorControl), "StartKnockdown", nameof(NoKnockdown));
            Skip(h, "freeCraft", typeof(Sons.Crafting.CraftingSystem), "ConsumeIngredientsForRecipe", nameof(FreeCraft));
            Skip(h, "keepItems", typeof(TheForest.Items.Inventory.PlayerInventory), "RemoveAllItemsOnDeath", nameof(KeepItems));
        }

        private static void Skip(HarmonyLib.Harmony h, string id, Type type, string method, string prefix)
        {
            try
            {
                var m = AccessTools.Method(type, method);
                if (m == null) throw new Exception($"{type.Name}.{method} introuvable");
                h.Patch(m, new HarmonyMethod(typeof(Patches), prefix));
                Reg.Toggle(id);
            }
            catch (Exception ex) { Log.Warn($"Option {id} indisponible : {ex.Message}"); }
        }

        // Renvoyer « false » empêche le jeu d'exécuter sa propre fonction.
        private static bool NoStructureDamage() => !Reg.IsOn("solidBuild");
        private static bool NoKnockdown() => !Reg.IsOn("noKnockdown");
        private static bool FreeCraft() => !Reg.IsOn("freeCraft");
        private static bool KeepItems() => !Reg.IsOn("keepItems");
    }
}
