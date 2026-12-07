using System;
using System.Collections.Generic;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch]
internal static class EvolutionPatch
{
    [HarmonyPatch(typeof(Weapon), nameof(Weapon.EvolveRequirementMet))]
    [HarmonyPostfix]
    private static void AfterEvolveRequirementMet(Weapon __instance, ref bool __result)
    {
        try
        {
            if (!EvolutionRegistry.TryGet(__instance.GetType(), out List<EvolutionRequirement>? extra) || extra is null)
                return;

            if (__instance.Level < __instance.WeaponStats.BaseMaxLevel)
            {
                __result = false;
                return;
            }

            if (__instance.EvolutionRequirements is null)
                __result = true;

            if (!__result)
                return;

            foreach (EvolutionRequirement req in extra)
            {
                if (!IsMet(req))
                {
                    __result = false;
                    return;
                }
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"evolution check failed for '{__instance.GetType().FullName}': {e.Message}");
        }
    }

    [HarmonyPatch(typeof(LevelUpMenu), "PopulateCorruptionRequirements")]
    [HarmonyPostfix]
    private static void AfterPopulateCorruptionRequirements(LevelUpMenu __instance)
    {
        if (__instance.CorruptionPairings is null || EvolutionRegistry.All.Count == 0)
            return;

        try
        {
            foreach (KeyValuePair<Type, List<EvolutionRequirement>> entry in EvolutionRegistry.All)
            {
                Weapon? weapon = WeaponLookup.LookUp(entry.Key);
                if (weapon is null)
                    continue;

                ItemIDs weaponId = weapon.ItemID;
                EnsurePairing(__instance.CorruptionPairings, weaponId);

                foreach (EvolutionRequirement req in entry.Value)
                {
                    ItemIDs? requiredId = ResolveItemId(req);
                    if (requiredId is null)
                        continue;

                    AddPair(__instance.CorruptionPairings, weaponId, requiredId.Value);
                    AddPair(__instance.CorruptionPairings, requiredId.Value, weaponId);
                }
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"evolution corruption pairings failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(LibraryMenu), nameof(LibraryMenu.WindowWidth), MethodType.Getter)]
    [HarmonyPostfix]
    private static void AfterLibraryMenuWindowWidth(ref int __result)
    {
        try
        {
            int count = 0;
            foreach (Type weaponType in WeaponLookup.WeaponTypes)
            {
                Weapon? weapon = WeaponLookup.LookUp(weaponType);
                if (weapon is not null && weapon.ItemID != ItemIDs.WindowShield && weapon.EvolutionRequirements is not null)
                    count++;
            }

            int columns = Math.Max(3, (count + 8) / 9);
            int neededWidth = columns * 150;
            if (neededWidth > __result)
                __result = neededWidth;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"library menu width calculation failed: {e.Message}");
        }
    }

    private static bool IsMet(EvolutionRequirement req)
    {
        var player = GameManager.Player;
        if (player is null)
            return false;

        if (req.Category == EvolutionRequirement.ItemCategory.Passive)
        {
            PassiveItem? passive = player.GetPassive(req.requiredItemType);
            return passive is not null && passive.Level >= passive.BaseMaxLevel;
        }

        Weapon? weapon = player.GetWeapon(req.requiredItemType);
        return weapon is not null && weapon.Level >= weapon.WeaponStats.BaseMaxLevel;
    }

    private static ItemIDs? ResolveItemId(EvolutionRequirement req)
    {
        if (req.Category == EvolutionRequirement.ItemCategory.Passive)
            return PassiveLookup.LookUp(req.requiredItemType)?.ItemID;

        return WeaponLookup.LookUp(req.requiredItemType)?.ItemID;
    }

    private static void EnsurePairing(Dictionary<ItemIDs, List<ItemIDs>> map, ItemIDs key)
    {
        if (!map.ContainsKey(key))
            map[key] = new List<ItemIDs>();
    }

    private static void AddPair(Dictionary<ItemIDs, List<ItemIDs>> map, ItemIDs from, ItemIDs to)
    {
        if (!map.TryGetValue(from, out List<ItemIDs>? list))
            map[from] = list = new List<ItemIDs>();

        if (!list.Contains(to))
            list.Add(to);
    }
}
