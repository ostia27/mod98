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
/// Entries are dropped before the game reads them. The first cleanup of a run writes
/// <c>save.dat.modcleanup.bak</c> when it does not exist yet, plus a timestamped copy.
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
            if (discoveries?.itemDiscoveries is null || known is null || known.Count == 0)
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
    private static bool IsKnownItem(string key)
    {
        if (!Enum.TryParse(key, out ItemIDs id))
            return false;

        if (Enum.IsDefined(typeof(ItemIDs), id))
            return true;

        ApiState state = ApiState.Instance;
        if (state.IsRegisteredItem(id))
            return true;

        // A registered item whose constructor threw has an unknown id; keeping numeric keys is cheaper
        // than dropping the progress of a mod that is still installed.
        return state.HasUnresolvedItemIds;
    }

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

            if (!File.Exists(path))
                return;

            // The first pre-cleanup copy is the reference; later removals must not overwrite it.
            string original = path + ".modcleanup.bak";
            if (!File.Exists(original))
                File.Copy(path, original);

            string stamped = $"{path}.modcleanup-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
            File.Copy(path, stamped, overwrite: true);
            Mod98Plugin.LogInfo($"save: backup written to {Path.GetFileName(stamped)}");
        }
        catch (Exception e)
        {
            Mod98Plugin.LogWarning($"save: backup failed: {e.Message}");
        }
    }
}
