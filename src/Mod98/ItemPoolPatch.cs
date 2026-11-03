using System;
using DesktopSurvivors.Pools;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// <see cref="AllItemPool.Reset"/> rebuilds the item list by hand and ignores
/// <c>WeaponLookup.WeaponTypes</c> and <c>PassiveLookup.PassiveTypes</c>, so the postfix re-adds mod items;
/// without them <c>AllItemPool.GetWeapon(ItemID)</c> finds nothing and the game fails
/// during initialization.
/// </summary>
[HarmonyPatch(typeof(AllItemPool), nameof(AllItemPool.Reset))]
internal static class ItemPoolPatch
{
    [HarmonyPostfix]
    private static void Postfix(AllItemPool __instance)
    {
        try
        {
            ApiState.Instance.AddRegisteredItems(__instance);
        }
        catch (Exception)
        {
            // A mod must not break the game.
        }
    }
}
