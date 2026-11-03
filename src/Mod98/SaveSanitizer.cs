using System;
using System.Collections.Generic;
using System.IO;
using DesktopSurvivors.Items.Hardware;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// Removes save data left behind by deleted mods.
///
/// The game stores progress by <c>ItemIDs</c> and by item title, so an item whose mod is gone leaves
/// entries in <c>save.dat</c> that the game cannot resolve, and the load fails with
/// <c>KeyNotFoundException</c> in <c>HardwareUpgradeManager.LoadUpgrades</c> or
/// <c>DiscoveryItemManager.LoadDiscoveries</c>.
///
/// Entries are dropped before the game reads them, and the file is backed up once.
/// </summary>
[HarmonyPatch]
internal static class SaveSanitizer
{
    private static bool backupMade;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(DiscoveryItemManager), "LoadDiscoveries")]
    private static void BeforeLoadDiscoveries()
    {
        try
        {
            SaveSystem.DiscoverySaveData? discoveries = SaveSystem.Current?.Discoveries;
            Dictionary<string, DiscoveryItem> known = DiscoveryItemManager.DiscoveryData;
            if (discoveries?.itemDiscoveries is null || known is null)
                return;

            int removed = discoveries.itemDiscoveries.RemoveAll(title => title is null || !known.ContainsKey(title));
            if (removed > 0)
            {
                Mod98Plugin.LogWarning($"save: dropped {removed} discovery entries of removed mods");
                BackupSave();
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"save cleanup (discoveries) failed: {e.Message}");
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(HardwareUpgradeManager), "LoadUpgrades")]
    private static void BeforeLoadUpgrades()
    {
        try
        {
            SaveSystem.UpgradeSaveData? upgrades = SaveSystem.Current?.Upgrades;
            if (upgrades is null)
                return;

            int removed = DropUnknown(upgrades.WeaponUpgrades, IsKnownItem);
            removed += DropUnknown(upgrades.HardwareUpgrades, IsKnownHardware);

            if (removed > 0)
            {
                Mod98Plugin.LogWarning($"save: dropped {removed} upgrade entries of removed mods");
                BackupSave();
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"save cleanup (upgrades) failed: {e.Message}");
        }
    }

    private static int DropUnknown(Dictionary<string, int> entries, Func<string, bool> isKnown)
    {
        if (entries is null) return 0;

        var stale = new List<string>();
        foreach (string key in entries.Keys)
            if (!isKnown(key))
                stale.Add(key);

        foreach (string key in stale)
            entries.Remove(key);

        return stale.Count;
    }

    /// <summary>True for a vanilla enum value or for an item (weapon, passive, drop) registered by a mod.</summary>
    private static bool IsKnownItem(string key) =>
        Enum.TryParse(key, out ItemIDs id) &&
        (Enum.IsDefined(typeof(ItemIDs), id) || ApiState.Instance.IsRegisteredItem(id));

    private static bool IsKnownHardware(string key) =>
        Enum.TryParse(key, out HardwareUpgradeManager.HardwareIDs id) && Enum.IsDefined(typeof(HardwareUpgradeManager.HardwareIDs), id);

    private static void BackupSave()
    {
        if (backupMade) return;
        backupMade = true;

        try
        {
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Desktop Survivors 98", "save.dat");

            if (File.Exists(path))
                File.Copy(path, path + ".modcleanup.bak", overwrite: true);
        }
        catch (Exception)
        {
            // The backup is a convenience, not a requirement.
        }
    }
}
