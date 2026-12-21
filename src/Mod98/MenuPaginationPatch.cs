using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.GameObjects;
using DesktopSurvivors.Items.Hardware;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

[HarmonyPatch]
internal static class MenuPaginationPatch
{
    private const int LibraryRows = 9;
    private const int LibraryColumns = 3;
    private const int LibraryPerPage = LibraryRows * LibraryColumns;
    private const int LibraryPagedHeight = 600;
    private const int LibraryRowStep = 60;
    private const int LibraryColStep = 150;

    private const int PiperColumns = 6;
    private const int PiperRows = 8;
    private const int PiperPerPage = PiperColumns * PiperRows;
    private const int PiperStartX = 30;
    private const int PiperStartY = 120;
    private const int PiperStep = 52;

    private const int TatterColumns = 8;
    private const int TatterUnpagedRows = 6;
    private const int TatterPagedRows = 5;
    private const int TatterUnpagedCapacity = TatterColumns * TatterUnpagedRows;
    private const int TatterPerPage = TatterColumns * TatterPagedRows;
    private const int TatterStartX = 20;
    private const int TatterStartY = 40;
    private const int TatterStep = 46;

    private const int RunSetupRows = 9;
    private const int RunSetupStartX = 170;
    private const int RunSetupStartY = 40;

    private static readonly ConditionalWeakTable<LibraryMenu, MenuPager> libraryPagers = new();
    private static readonly ConditionalWeakTable<PiperShopMenu, PiperPaginationState> piperStates = new();
    private static readonly ConditionalWeakTable<TatterMenu, MenuPager> tatterPagers = new();
    private static readonly ConditionalWeakTable<RunSetupMenu, MenuPager> runSetupPagers = new();

    private static readonly FieldInfo? librarySectionsField = AccessTools.Field(typeof(LibraryMenu), "sections");
    private static readonly FieldInfo? piperUpgradeButtonsField = AccessTools.Field(typeof(PiperShopMenu), "upgradeItemButtons");
    private static readonly FieldInfo? piperCursorButtonsField = AccessTools.Field(typeof(PiperShopMenu), "cursorItemButtons");
    private static readonly FieldInfo? piperSelectedHardwareField = AccessTools.Field(typeof(PiperShopMenu), "selectedHardwareButton");
    private static readonly FieldInfo? piperSelectedCursorField = AccessTools.Field(typeof(PiperShopMenu), "selectedCursorButton");
    private static readonly FieldInfo? piperIsHardwareViewField = AccessTools.Field(typeof(PiperShopMenu), "isHardwareView");
    private static readonly FieldInfo? tatterItemSelectionViewField = AccessTools.Field(typeof(TatterMenu), "itemSelectionView");
    private static readonly FieldInfo? tatterItemButtonsField = AccessTools.Field(typeof(TatterMenu), "itemButtons");
    private static readonly FieldInfo? runSetupCursorButtonsField = AccessTools.Field(typeof(RunSetupMenu), "cursorSelectionButtons");
    private static readonly FieldInfo? runSetupZoneButtonsField = AccessTools.Field(typeof(RunSetupMenu), "zoneSelectionButtons");
    private static readonly FieldInfo? explorerCurrentSelectionField = AccessTools.Field(typeof(ExplorerWindowBase), "currentSelection");

    private static FieldInfo? corruptionOwnerField;

    private sealed class PiperPaginationState
    {
        internal MenuPager Pager = null!;
        internal List<List<GameObject>> HardwarePages = new();
        internal List<List<GameObject>> CursorPages = new();
        internal int HardwarePage;
        internal int CursorPage;
    }

    private static int CountLibraryEvolutions()
    {
        int count = 0;
        foreach (Type weaponType in WeaponLookup.WeaponTypes)
        {
            Weapon? weapon = WeaponLookup.LookUp(weaponType);
            if (weapon is not null && weapon.ItemID != ItemIDs.WindowShield && weapon.EvolutionRequirements is not null)
                count++;
        }

        return count;
    }

    [HarmonyPatch(typeof(LibraryMenu), nameof(LibraryMenu.WindowHeight), MethodType.Getter)]
    [HarmonyPostfix]
    private static void AfterLibraryWindowHeight(ref int __result)
    {
        try
        {
            if (CountLibraryEvolutions() > LibraryPerPage && __result < LibraryPagedHeight)
                __result = LibraryPagedHeight;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"library window height failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(LibraryMenu), nameof(LibraryMenu.Awake))]
    [HarmonyPostfix]
    private static void AfterLibraryAwake(LibraryMenu __instance)
    {
        try
        {
            if (librarySectionsField?.GetValue(__instance) is not IList sections || sections.Count <= LibraryPerPage)
                return;

            var owners = new List<GameObject>(sections.Count);
            for (int i = 0; i < sections.Count; i++)
            {
                object? section = sections[i];
                if (section is null)
                    continue;

                corruptionOwnerField ??= AccessTools.Field(section.GetType(), "owner");
                if (corruptionOwnerField?.GetValue(section) is not GameObject owner)
                    continue;

                int pageSlot = i % LibraryPerPage;
                int col = pageSlot / LibraryRows;
                int row = pageSlot % LibraryRows;
                owner.Position = new Vector2(30 + col * LibraryColStep, 45 + row * LibraryRowStep);
                owners.Add(owner);
            }

            List<List<GameObject>> pages = MenuPager.Split(owners, LibraryPerPage);
            if (pages.Count <= 1)
                return;

            int halfWidth = __instance.WindowWidth / 2;
            int barY = __instance.WindowHeight - 30;
            var pager = new MenuPager(
                __instance.GameObject,
                __instance.Window(),
                halfWidth - 80 - 40,
                halfWidth + 40,
                barY,
                80,
                UIManager.Black);

            pager.SetPages(pages, 0);
            libraryPagers.Add(__instance, pager);

            __instance.GameObject.AddBehavior(new LateEnableHook(() =>
            {
                if (!__instance.GameObject.Enabled)
                    return;

                pager.SetOwnerWindow(__instance.Window());
                pager.ApplyPage(0);
            }));
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"library pagination setup failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(PiperShopMenu), nameof(PiperShopMenu.Awake))]
    [HarmonyPostfix]
    private static void AfterPiperAwake(PiperShopMenu __instance)
    {
        try
        {
            var hardwareButtons = CollectPiperHardwareButtons(__instance);
            var cursorButtons = CollectPiperCursorButtons(__instance);

            if (hardwareButtons.Count <= PiperPerPage && cursorButtons.Count <= PiperPerPage)
                return;

            LayoutGrid(hardwareButtons, PiperColumns, PiperPerPage, PiperStartX, PiperStartY, PiperStep, PiperStep);
            LayoutGrid(cursorButtons, PiperColumns, PiperPerPage, PiperStartX, PiperStartY, PiperStep, PiperStep);

            var state = new PiperPaginationState
            {
                HardwarePages = MenuPager.Split(hardwareButtons, PiperPerPage),
                CursorPages = MenuPager.Split(cursorButtons, PiperPerPage),
            };

            state.Pager = new MenuPager(
                __instance.GameObject,
                __instance.Window(),
                160,
                312,
                __instance.WindowHeight - 52,
                74,
                Color.White,
                page => OnPiperPageChanged(__instance, state, page));

            piperStates.Add(__instance, state);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"piper pagination setup failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(PiperShopMenu), "SwapToHardwareView")]
    [HarmonyPostfix]
    private static void AfterPiperSwapHardware(PiperShopMenu __instance)
    {
        try
        {
            if (!__instance.GameObject.Enabled || !piperStates.TryGetValue(__instance, out PiperPaginationState? state))
                return;

            state.Pager.SetOwnerWindow(__instance.Window());
            UIButton? selected = piperSelectedHardwareField?.GetValue(__instance) as UIButton;
            int targetPage = selected is not null
                ? FindPage(state.HardwarePages, selected.GameObject)
                : state.HardwarePage;
            state.HardwarePage = targetPage;
            state.Pager.SetPages(state.HardwarePages, targetPage);
            RestorePiperSelection(__instance, selected);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"piper hardware page apply failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(PiperShopMenu), "SwapToCursorsView")]
    [HarmonyPostfix]
    private static void AfterPiperSwapCursors(PiperShopMenu __instance)
    {
        try
        {
            if (!__instance.GameObject.Enabled || !piperStates.TryGetValue(__instance, out PiperPaginationState? state))
                return;

            state.Pager.SetOwnerWindow(__instance.Window());
            UIButton? selected = piperSelectedCursorField?.GetValue(__instance) as UIButton;
            int targetPage = selected is not null
                ? FindPage(state.CursorPages, selected.GameObject)
                : state.CursorPage;
            state.CursorPage = targetPage;
            state.Pager.SetPages(state.CursorPages, targetPage);
            RestorePiperSelection(__instance, selected);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"piper cursor page apply failed: {e.Message}");
        }
    }

    private static void OnPiperPageChanged(PiperShopMenu menu, PiperPaginationState state, int page)
    {
        bool hardwareView = piperIsHardwareViewField?.GetValue(menu) is not bool flag || flag;
        if (hardwareView)
        {
            state.HardwarePage = page;
            RestorePiperSelection(menu, piperSelectedHardwareField?.GetValue(menu) as UIButton);
        }
        else
        {
            state.CursorPage = page;
            RestorePiperSelection(menu, piperSelectedCursorField?.GetValue(menu) as UIButton);
        }
    }

    private static void RestorePiperSelection(PiperShopMenu menu, UIButton? selected)
    {
        menu.RefreshButtons();
        if (selected is not null && selected.GameObject.Enabled)
            selected.LockButton(lockState: true);
    }

    private static List<GameObject> CollectPiperHardwareButtons(PiperShopMenu menu)
    {
        var result = new List<GameObject>();
        if (piperUpgradeButtonsField?.GetValue(menu) is not Dictionary<HardwareUpgradeItem, UIButton> map)
            return result;

        foreach (HardwareUpgradeItem item in HardwareUpgradeManager.Instance.GetHardwareUpgrades().Values)
        {
            if (map.TryGetValue(item, out UIButton? button))
                result.Add(button.GameObject);
        }

        foreach (HardwareUpgradeItem item in HardwareUpgradeManager.Instance.GetWeaponUpgrades().Values)
        {
            if (map.TryGetValue(item, out UIButton? button))
                result.Add(button.GameObject);
        }

        return result;
    }

    private static List<GameObject> CollectPiperCursorButtons(PiperShopMenu menu)
    {
        var result = new List<GameObject>();
        if (piperCursorButtonsField?.GetValue(menu) is not Dictionary<CursorManager.CursorType, UIButton> map)
            return result;

        foreach (CursorData data in CursorManager.Instance.allCursorData.Values)
        {
            if (data.CursorType == CursorManager.CursorType.Random)
                continue;

            if (map.TryGetValue(data.CursorType, out UIButton? button))
                result.Add(button.GameObject);
        }

        return result;
    }

    [HarmonyPatch(typeof(TatterMenu), "BuildItemSelectionView")]
    [HarmonyPostfix]
    private static void AfterTatterBuildItems(TatterMenu __instance)
    {
        try
        {
            if (tatterItemSelectionViewField?.GetValue(__instance) is not GameObject selectionView)
                return;

            if (tatterItemButtonsField?.GetValue(__instance) is not Dictionary<string, (ItemIDs, UIButton)> buttons)
                return;

            if (buttons.Count <= TatterUnpagedCapacity)
                return;

            var objects = new List<GameObject>(buttons.Count);
            foreach ((ItemIDs _, UIButton button) in buttons.Values)
                objects.Add(button.GameObject);

            LayoutGrid(objects, TatterColumns, TatterPerPage, TatterStartX, TatterStartY, TatterStep, TatterStep);
            List<List<GameObject>> pages = MenuPager.Split(objects, TatterPerPage);
            if (pages.Count <= 1)
                return;

            int halfWidth = __instance.WindowWidth / 2;
            var pager = new MenuPager(
                selectionView,
                __instance.Window(),
                halfWidth - 80 - 40,
                halfWidth + 40,
                __instance.WindowHeight - 36,
                80,
                Color.White);

            pager.SetPages(pages, 0);
            tatterPagers.Add(__instance, pager);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"tatter pagination setup failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(TatterMenu), "OpenItemSelectionView")]
    [HarmonyPostfix]
    private static void AfterTatterOpenItems(TatterMenu __instance)
    {
        try
        {
            if (!__instance.GameObject.Enabled || !tatterPagers.TryGetValue(__instance, out MenuPager? pager))
                return;

            pager.SetOwnerWindow(__instance.Window());
            pager.ApplyPage(0);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"tatter page apply failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RunSetupMenu), nameof(RunSetupMenu.Awake))]
    [HarmonyPostfix]
    private static void AfterRunSetupAwake(RunSetupMenu __instance)
    {
        try
        {
            var pager = new MenuPager(
                __instance.GameObject,
                __instance.Window(),
                140,
                302,
                __instance.WindowHeight - 30,
                68,
                UIManager.Black,
                _ => ClearRunSetupSelection(__instance));

            runSetupPagers.Add(__instance, pager);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"run setup pagination setup failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RunSetupMenu), "ChangeToCursorSelect")]
    [HarmonyPostfix]
    private static void AfterRunSetupCursorSelect(RunSetupMenu __instance)
    {
        try
        {
            if (!runSetupPagers.TryGetValue(__instance, out MenuPager? pager))
                return;

            if (!__instance.GameObject.Enabled)
            {
                pager.HideControls();
                return;
            }

            if (runSetupCursorButtonsField?.GetValue(__instance) is not Dictionary<CursorManager.CursorType, CursorSelectionButton> map)
                return;

            var objects = new List<GameObject>(map.Count);
            foreach (CursorSelectionButton button in map.Values)
                objects.Add(button.GameObject);

            ApplyRunSetupPages(__instance, pager, objects);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"run setup cursor pagination failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RunSetupMenu), "ChangeToLevelSelect")]
    [HarmonyPostfix]
    private static void AfterRunSetupLevelSelect(RunSetupMenu __instance)
    {
        try
        {
            if (!runSetupPagers.TryGetValue(__instance, out MenuPager? pager))
                return;

            if (!__instance.GameObject.Enabled)
            {
                pager.HideControls();
                return;
            }

            if (runSetupZoneButtonsField?.GetValue(__instance) is not Dictionary<ZoneManager.ZoneIDs, ZoneSelectionButton> map)
                return;

            var objects = new List<GameObject>(map.Count);
            foreach (ZoneSelectionButton button in map.Values)
                objects.Add(button.GameObject);

            ApplyRunSetupPages(__instance, pager, objects);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"run setup zone pagination failed: {e.Message}");
        }
    }

    private static void ApplyRunSetupPages(RunSetupMenu menu, MenuPager pager, List<GameObject> objects)
    {
        int cols = Math.Max(1, menu.OptionPerRow);
        int perPage = cols * RunSetupRows;
        int pitch = menu.SelectionSize + menu.Padding;

        LayoutGrid(objects, cols, perPage, RunSetupStartX, RunSetupStartY, pitch, pitch);
        pager.SetOwnerWindow(menu.Window());
        pager.SetPages(MenuPager.Split(objects, perPage), 0);
    }

    private static void ClearRunSetupSelection(RunSetupMenu menu)
    {
        if (explorerCurrentSelectionField?.GetValue(menu) is DoubleClickButton selected)
        {
            selected.DeSelect();
            explorerCurrentSelectionField.SetValue(menu, null);
        }
    }

    private static void LayoutGrid(
        IReadOnlyList<GameObject> items,
        int columns,
        int perPage,
        int startX,
        int startY,
        int stepX,
        int stepY)
    {
        for (int i = 0; i < items.Count; i++)
        {
            int slot = i % perPage;
            int row = slot / columns;
            int col = slot % columns;
            items[i].Position = new Vector2(startX + col * stepX, startY + row * stepY);
        }
    }

    private static int FindPage(List<List<GameObject>> pages, GameObject target)
    {
        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i].Contains(target))
                return i;
        }

        return 0;
    }
}
