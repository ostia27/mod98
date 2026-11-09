using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects;
using DesktopSurvivors.Managers;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>
/// Shows zones registered by mods in the run setup zone list. Framework-internal; mods call RegisterZone only.
/// </summary>
[HarmonyPatch]
internal static class ZoneSelectionPatch
{
    /// <summary>Side of one cell in <c>Spr_UI_ZoneIcons</c>; the game addresses it by <c>32 * (int)zoneID</c>.</summary>
    private const int IconSize = 32;

    // Resolved on first use, not in a static initializer: a renamed game field would otherwise turn into a
    // TypeInitializationException while Harmony applies the patches, which breaks every patch in the assembly.
    private static AccessTools.FieldRef<RunSetupMenu, Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton>>? buttons;
    private static AccessTools.FieldRef<ZoneSelectionButton, ZoneManager.ZoneIDs>? buttonZone;
    private static bool buttonsUnavailable;
    private static bool buttonZoneUnavailable;

    // RePopulateZones walks Enum.GetValues(ZoneIDs), so a mod id is never in that loop and the button is added
    // below. ZoneData.Available stays untouched: GameManager.Initialize takes the last available zone as
    // currentZone, so claiming true there would make the game start in a mod zone.
    [HarmonyPatch(typeof(RunSetupMenu), "RePopulateZones")]
    [HarmonyPostfix]
    private static void AfterPopulate(RunSetupMenu __instance)
    {
        try
        {
            AccessTools.FieldRef<RunSetupMenu, Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton>>? getButtons =
                GetButtons();
            if (getButtons is null)
                return;

            Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton> entries = getButtons(__instance);
            if (entries is null)
                return;

            int perRow = Math.Max(1, __instance.OptionPerRow);

            foreach (ZoneManager.ZoneIDs zone in ZoneRegistry.CustomZones)
            {
                if (entries.ContainsKey(zone))
                    continue;

                ZoneData data = ZoneManager.Instance.GetZoneData(zone);
                int index = entries.Count;
                var child = new GameObject("Zone Button " + data.zoneTitle + ".exe");
                var button = new ZoneSelectionButton(
                    zone, __instance, data.zoneTitle + ".exe", index / perRow, index % perRow);

                child.AddBehavior(button, false);
                __instance.GameObject.AddChild(child);
                child.Disable();
                entries[zone] = button;
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"zone menu failed: {e.Message}");
        }
    }

    /// <summary>SetupIcon builds the sprite from <c>32 * (int)zoneID</c>, which is outside the atlas for a mod zone.</summary>
    [HarmonyPatch(typeof(ZoneSelectionButton), nameof(ZoneSelectionButton.SetupIcon))]
    [HarmonyPostfix]
    private static void AfterSetupIcon(ZoneSelectionButton __instance)
    {
        try
        {
            AccessTools.FieldRef<ZoneSelectionButton, ZoneManager.ZoneIDs>? getZone = GetButtonZone();
            if (getZone is null)
                return;

            ZoneManager.ZoneIDs zone = getZone(__instance);
            if (!ZoneRegistry.IsCustom(zone))
                return;

            Sprite? icon = IconOf(__instance);
            if (icon is not null)
                ShowArtZone(icon, zone);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"zone button icon failed: {e.Message}");
        }
    }

    /// <summary>SelectZone applies <c>32 * (int)zoneData.zoneID</c> to the stats header icon.</summary>
    [HarmonyPatch(typeof(RunSetupMenu), nameof(RunSetupMenu.SelectZone))]
    [HarmonyPostfix]
    private static void AfterSelectZone(RunSetupMenu __instance, ZoneData zoneData)
    {
        try
        {
            if (!ZoneRegistry.IsCustom(zoneData.zoneID))
                return;

            Sprite? icon = __instance.zoneStats?.headerIcon;
            if (icon is not null)
                ShowArtZone(icon, zoneData.zoneID);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"zone header icon failed: {e.Message}");
        }
    }

    /// <summary>Resolves <c>RunSetupMenu.zoneSelectionButtons</c> once; a missing field disables the feature, not the patch.</summary>
    private static AccessTools.FieldRef<RunSetupMenu, Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton>>? GetButtons()
    {
        if (buttons is not null)
            return buttons;

        if (buttonsUnavailable)
            return null;

        try
        {
            buttons = AccessTools.FieldRefAccess<RunSetupMenu, Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton>>(
                "zoneSelectionButtons");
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
            $"zone buttons: RunSetupMenu.zoneSelectionButtons is unavailable; zone buttons are disabled ({reason})");
    }

    /// <summary>Resolves <c>ZoneSelectionButton.zoneID</c> once; without it the icon is left as the game built it.</summary>
    private static AccessTools.FieldRef<ZoneSelectionButton, ZoneManager.ZoneIDs>? GetButtonZone()
    {
        if (buttonZone is not null)
            return buttonZone;

        if (buttonZoneUnavailable)
            return null;

        try
        {
            buttonZone = AccessTools.FieldRefAccess<ZoneSelectionButton, ZoneManager.ZoneIDs>("zoneID");
        }
        catch (Exception e)
        {
            DisableButtonZone(e.Message);
            return null;
        }

        if (buttonZone is null)
        {
            DisableButtonZone("FieldRefAccess returned null");
            return null;
        }

        return buttonZone;
    }

    private static void DisableButtonZone(string reason)
    {
        buttonZoneUnavailable = true;
        Mod98Plugin.LogError(
            $"zone buttons: ZoneSelectionButton.zoneID is unavailable; mod zone icons stay vanilla ({reason})");
    }

    /// <summary>Moves the 32x32 source cell to the vanilla art zone the mod zone reuses, keeping the row and size.</summary>
    private static void ShowArtZone(Sprite sprite, ZoneManager.ZoneIDs zone)
    {
        Rectangle source = sprite.SourceRectangle;
        sprite.SetSourceRectangle(
            IconSize * (int)ZoneRegistry.ArtZoneOf(zone), source.Y, source.Width, source.Height);
    }

    /// <summary>The zone icon is the only sprite on the button drawn from the zone icon atlas.</summary>
    private static Sprite? IconOf(ZoneSelectionButton button)
    {
        Texture2D? atlas = ResourceManager.GetSprite(SpriteID.Spr_UI_ZoneIcons);
        if (atlas is null)
            return null;

        foreach (GameBehavior behavior in button.GameObject.GetBehaviors())
        {
            if (behavior is Sprite sprite && ReferenceEquals(sprite.Texture, atlas))
                return sprite;
        }

        return null;
    }
}
