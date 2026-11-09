using System;
using System.Collections.Generic;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// Adds the lore of every registered <see cref="ModWeapon"/> to the Library. The vanilla
/// <see cref="LibraryItemManager.Initialize"/> rebuilds the dictionary from scratch, so the postfix runs after
/// every call and re-adds the mod entries. Only the dictionary is touched here, never the menu: the Library menu
/// is built later from the same dictionary.
/// </summary>
[HarmonyPatch(typeof(LibraryItemManager), nameof(LibraryItemManager.Initialize))]
internal static class LibraryPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        try
        {
            AddLoreItems();
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(LibraryPatch)}: library lore failed: {e}");
        }
    }

    /// <summary>Adds one unlocked entry per registered weapon with non-empty lore; existing keys win.</summary>
    private static void AddLoreItems()
    {
        Dictionary<Type, LibraryItem>? items = LibraryItemManager.LoreItems;
        if (items is null)
        {
            Mod98Plugin.LogError(
                $"{nameof(LibraryPatch)}: {nameof(LibraryItemManager.LoreItems)} is still null after Initialize");
            return;
        }

        int added = 0;

        foreach (KeyValuePair<Type, (string Title, string Text)> entry in ModWeaponRegistry.LoreItems)
        {
            if (string.IsNullOrEmpty(entry.Value.Text))
                continue;

            // Initialize may run again and another mod may have claimed the type already.
            if (items.ContainsKey(entry.Key))
                continue;

            items[entry.Key] = new LibraryItem
            {
                weaponType = entry.Key,
                loreTitle = entry.Value.Title,
                loreText = entry.Value.Text,
                locked = false,
            };
            added++;
        }

        if (added > 0)
            Mod98Plugin.LogInfo($"library: {added} mod weapon lore entr{(added == 1 ? "y" : "ies")} added");
    }
}
