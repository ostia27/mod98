using System;
using System.Collections.Generic;
using System.Reflection;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch]
internal static class LevelUpSectionPatch
{
    private const string SectionTypeName = "DesktopSurvivors.Behaviors.UI.LevelUpSection";

    private const string SetPassiveName = "SetPassive";

    private const string OwnerFieldName = "owner";

    private static readonly LazyType sectionType = new(
        SectionTypeName,
        $"{nameof(LevelUpSectionPatch)}: '{SectionTypeName}' is unavailable; shim disabled");

    private static readonly LazyFieldRef<object, LevelUpMenu> ownerField = new(
        () => sectionType.Resolve() is Type section ? AccessTools.FieldRefAccess<LevelUpMenu>(section, OwnerFieldName) : null,
        $"{nameof(LevelUpSectionPatch)}: {SectionTypeName}.{OwnerFieldName} is unavailable; " +
        "a mod passive without a corruption pairing may still fail");

    private static MethodBase? TargetMethod()
    {
        Type? section = sectionType.Resolve();
        return section is null ? null : AccessTools.Method(section, SetPassiveName, new[] { typeof(PassiveItem) });
    }

    [HarmonyPrefix]
    private static void Prefix(object? __instance, PassiveItem? passiveItem)
    {
        if (__instance is null || passiveItem is null)
            return;

        try
        {
            var getOwner = ownerField.Resolve();
            if (getOwner is null)
                return;

            LevelUpMenu? owner = getOwner(__instance);
            Dictionary<ItemIDs, List<ItemIDs>>? pairings = owner?.CorruptionPairings;
            if (pairings is null)
                return;

            ItemIDs itemId = passiveItem.ItemID;
            if (pairings.ContainsKey(itemId))
                return;

            pairings.Add(itemId, new List<ItemIDs>());
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(LevelUpSectionPatch)}: corruption pairing failed: {e.Message}");
        }
    }
}
