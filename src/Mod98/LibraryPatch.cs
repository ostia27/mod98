using System;
using System.Collections.Generic;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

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

        foreach (KeyValuePair<Type, (string Title, string Text)> entry in ModItemRegistry.LoreItems)
        {
            if (string.IsNullOrEmpty(entry.Value.Text))
                continue;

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
