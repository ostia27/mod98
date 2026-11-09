using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.GameObjects;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>Makes mod cursors available, owns them and adds their buttons to the run setup menu.</summary>
[HarmonyPatch]
internal static class CursorPatch
{
    // Resolved on first use, not in a static initializer: a renamed game field would otherwise turn into a
    // TypeInitializationException while Harmony applies the patches, which breaks every patch in the assembly.
    private static AccessTools.FieldRef<RunSetupMenu, Dictionary<CursorManager.CursorType, CursorSelectionButton>>? buttons;
    private static bool buttonsUnavailable;

    [HarmonyPatch(typeof(CursorData), nameof(CursorData.Available))]
    [HarmonyPrefix]
    private static bool Available(CursorData __instance, ref bool __result)
    {
        if (!CursorRegistry.IsCustom(__instance.CursorType))
            return true;

        __result = true;
        return false;
    }

    [HarmonyPatch(typeof(CursorData), nameof(CursorData.Purchased))]
    [HarmonyPrefix]
    private static bool Purchased(CursorData __instance, ref bool __result)
    {
        if (!CursorRegistry.IsCustom(__instance.CursorType))
            return true;

        __result = true;
        return false;
    }

    [HarmonyPatch(typeof(CursorData), nameof(CursorData.Purchase))]
    [HarmonyPrefix]
    private static bool Purchase(CursorData __instance) => !CursorRegistry.IsCustom(__instance.CursorType);
    [HarmonyPatch(typeof(CursorManager), nameof(CursorManager.RePopulateCursors))]
    [HarmonyPostfix]
    private static void AfterManagerPopulate(CursorManager __instance) => CursorRegistry.Apply(__instance);

    [HarmonyPatch(typeof(CursorManager), nameof(CursorManager.GetCurrentCost))]
    [HarmonyPrefix]
    private static bool CurrentCost(ref int __result)
    {
        if (!CursorRegistry.HasCustom)
            return true;

        CursorManager manager = CursorManager.Instance;
        if (manager.allCursorData is null)
            return true;

        int purchased = 0;
        foreach (CursorData data in manager.allCursorData.Values)
            if (!CursorRegistry.IsCustom(data.CursorType) && data.Purchased())
                purchased++;

        __result = (int)MathF.Round(
            CursorManager.BaseCursorPrice * MathF.Pow(1f + CursorManager.CursorPriceIncrease, purchased - 1));
        return false;
    }
    [HarmonyPatch(typeof(RunSetupMenu), "RePopulateCursors")]
    [HarmonyPostfix]
    private static void AfterMenuPopulate(RunSetupMenu __instance)
    {
        try
        {
            CursorRegistry.Apply(CursorManager.Instance);

            AccessTools.FieldRef<RunSetupMenu, Dictionary<CursorManager.CursorType, CursorSelectionButton>>? getButtons =
                GetButtons();
            if (getButtons is null)
                return;

            Dictionary<CursorManager.CursorType, CursorSelectionButton> entries = getButtons(__instance);
            if (entries is null)
                return;

            int perRow = Math.Max(1, __instance.OptionPerRow);

            foreach (CursorDefinition cursor in CursorRegistry.Definitions)
            {
                if (entries.ContainsKey(cursor.CursorType))
                    continue;

                int index = entries.Count;
                var child = new GameObject("Cursor Button " + cursor.Title);
                var button = new CursorSelectionButton(
                    cursor.Title, cursor.CursorType, __instance, index / perRow, index % perRow);

                child.AddBehavior(button, false);
                __instance.GameObject.AddChild(child);
                entries[cursor.CursorType] = button;
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"cursor menu failed: {e.Message}");
        }
    }

    /// <summary>Resolves <c>RunSetupMenu.cursorSelectionButtons</c> once; a missing field disables the menu entries only.</summary>
    private static AccessTools.FieldRef<RunSetupMenu, Dictionary<CursorManager.CursorType, CursorSelectionButton>>? GetButtons()
    {
        if (buttons is not null)
            return buttons;

        if (buttonsUnavailable)
            return null;

        try
        {
            buttons = AccessTools.FieldRefAccess<RunSetupMenu, Dictionary<CursorManager.CursorType, CursorSelectionButton>>(
                "cursorSelectionButtons");
        }
        catch (Exception e)
        {
            DisableButtons(e.Message);
            return null;
        }

        if (buttons is null)
        {
            DisableButtons("FieldRefAccess returned null");
            return null;
        }

        return buttons;
    }

    private static void DisableButtons(string reason)
    {
        buttonsUnavailable = true;
        Mod98Plugin.LogError(
            $"cursor buttons: RunSetupMenu.cursorSelectionButtons is unavailable; cursor buttons are disabled ({reason})");
    }
}
