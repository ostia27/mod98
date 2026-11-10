using System;
using System.Collections.Generic;
using System.Reflection;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// <c>LevelUpMenu.PopulateCorruptionRequirements</c> fills <c>CorruptionPairings</c> only for the weapons and passives
/// a vanilla corruption recipe names, while <c>LevelUpSection.SetPassive</c> indexes that dictionary for every passive
/// card it builds, so a mod passive without a recipe throws <see cref="KeyNotFoundException"/>. The prefix gives such a
/// passive an empty pairing list: the card then shows no corruption icons, like a vanilla passive no recipe mentions,
/// and every pairing the menu did populate is left untouched.
/// </summary>
/// <remarks>
/// <c>LevelUpSection</c> is internal, so the target method is resolved by type name; <see cref="LevelUpMenu"/> and
/// <see cref="PassiveItem"/> are public. The private <c>owner</c> field is read through an <c>AccessTools.FieldRef</c>
/// built on first use, so a renamed field disables only this shim and logs once instead of failing patch application.
/// </remarks>
[HarmonyPatch]
internal static class LevelUpSectionPatch
{
    /// <summary>Internal type holding <c>SetPassive</c>; it cannot be referenced with <c>typeof</c>.</summary>
    private const string SectionTypeName = "DesktopSurvivors.Behaviors.UI.LevelUpSection";

    private const string SetPassiveName = "SetPassive";

    /// <summary>Private <see cref="LevelUpMenu"/> field the section keeps its menu in.</summary>
    private const string OwnerFieldName = "owner";

    private static Type? sectionType;
    private static bool sectionTypeUnavailable;

    // Built on first use, not in a static initializer: a renamed game field must not turn into a
    // TypeInitializationException while Harmony applies the patches, which would break every patch in the assembly.
    private static AccessTools.FieldRef<object, LevelUpMenu>? ownerField;
    private static bool ownerFieldUnavailable;

    /// <summary>Targets the internal <c>LevelUpSection.SetPassive</c>; no type is available to the compiler here.</summary>
    private static MethodBase? TargetMethod()
    {
        Type? section = SectionType();
        return section is null ? null : AccessTools.Method(section, SetPassiveName, new[] { typeof(PassiveItem) });
    }

    /// <summary>Adds the missing <c>CorruptionPairings</c> entry before the section dereferences it.</summary>
    [HarmonyPrefix]
    private static void Prefix(object? __instance, PassiveItem? passiveItem)
    {
        if (__instance is null || passiveItem is null)
            return;

        try
        {
            AccessTools.FieldRef<object, LevelUpMenu>? getOwner = OwnerField();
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
            // A compatibility shim must never take the level-up menu down with it.
            Mod98Plugin.LogError($"{nameof(LevelUpSectionPatch)}: corruption pairing failed: {e.Message}");
        }
    }

    /// <summary>Resolves <c>LevelUpSection</c> once; a missing type disables the shim, not the patch set.</summary>
    private static Type? SectionType()
    {
        if (sectionType is not null)
            return sectionType;

        if (sectionTypeUnavailable)
            return null;

        try
        {
            sectionType = AccessTools.TypeByName(SectionTypeName);
        }
        catch (Exception)
        {
            sectionType = null;
        }

        if (sectionType is null)
        {
            sectionTypeUnavailable = true;
            Mod98Plugin.LogError($"{nameof(LevelUpSectionPatch)}: '{SectionTypeName}' is unavailable; shim disabled");
            return null;
        }

        return sectionType;
    }

    /// <summary>Resolves the private <c>LevelUpSection.owner</c> field once; null means the shim does nothing.</summary>
    private static AccessTools.FieldRef<object, LevelUpMenu>? OwnerField()
    {
        if (ownerField is not null)
            return ownerField;

        if (ownerFieldUnavailable)
            return null;

        Type? section = SectionType();
        if (section is null)
            return null;

        try
        {
            ownerField = AccessTools.FieldRefAccess<LevelUpMenu>(section, OwnerFieldName);
        }
        catch (Exception e)
        {
            DisableOwnerField(e.Message);
            return null;
        }

        if (ownerField is null)
        {
            DisableOwnerField("FieldRefAccess returned null");
            return null;
        }

        return ownerField;
    }

    private static void DisableOwnerField(string reason)
    {
        ownerFieldUnavailable = true;
        Mod98Plugin.LogError(
            $"{nameof(LevelUpSectionPatch)}: {SectionTypeName}.{OwnerFieldName} is unavailable; " +
            $"a mod passive without a corruption pairing may still fail ({reason})");
    }
}
