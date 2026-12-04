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

[HarmonyPatch]
internal static class ZoneSelectionPatch
{
    private const int IconSize = 32;

    private static readonly LazyFieldRef<RunSetupMenu, Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton>> buttons =
        new("zoneSelectionButtons", "zone buttons: RunSetupMenu.zoneSelectionButtons is unavailable; zone buttons are disabled");

    private static readonly LazyFieldRef<ZoneSelectionButton, ZoneManager.ZoneIDs> buttonZone =
        new("zoneID", "zone buttons: ZoneSelectionButton.zoneID is unavailable; mod zone icons stay vanilla");

    [HarmonyPatch(typeof(ZoneManager), "PopulateZones")]
    [HarmonyPostfix]
    private static void AfterPopulateZones(ZoneManager __instance)
    {
        try
        {
            ZoneRegistry.ApplyZoneEnemies(__instance);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"zone enemy injection failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RunSetupMenu), "RePopulateZones")]
    [HarmonyPostfix]
    private static void AfterPopulate(RunSetupMenu __instance)
    {
        try
        {
            var getButtons = buttons.Resolve();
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

    [HarmonyPatch(typeof(ZoneSelectionButton), nameof(ZoneSelectionButton.SetupIcon))]
    [HarmonyPostfix]
    private static void AfterSetupIcon(ZoneSelectionButton __instance)
    {
        try
        {
            var getZone = buttonZone.Resolve();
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

    private static void ShowArtZone(Sprite sprite, ZoneManager.ZoneIDs zone)
    {
        Rectangle source = sprite.SourceRectangle;
        int cell = ZoneRegistry.TryGetIconSlot(zone, out int slot) ? slot : (int)ZoneRegistry.ArtZoneOf(zone);
        sprite.SetSourceRectangle(IconSize * cell, source.Y, source.Width, source.Height);
    }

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
