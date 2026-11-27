using System;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Behaviors.Projectile;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors.Managers;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

[HarmonyPatch]
internal static class CombatPatch
{
    private static readonly LazyFieldRef<Enemy, bool> spawnShieldApplied = new(
        "spawnShieldApplied",
        "CombatPatch: Enemy.spawnShieldApplied is unavailable; spawn shield check skipped");

    [HarmonyPatch(typeof(Enemy), nameof(Enemy.TakeDamage))]
    [HarmonyPrefix]
    private static bool BeforeEnemyTakeDamage(
        Enemy __instance,
        Weapon? weaponSrc,
        Projectile? source,
        ref float knockback,
        ref float damage,
        ref bool isCritical,
        string extraInfo,
        ref bool __result)
    {
        if (!Api.Events.HasBeforeEnemyDamagedHandlers)
            return true;

        if (__instance.GameObject is null || __instance.isDead || !__instance.canTakeDamage || damage <= 0f)
            return true;

        var getShield = spawnShieldApplied.Resolve();
        if (getShield is not null && getShield(__instance))
            return true;

        try
        {
            var context = new EnemyDamageContext(__instance, weaponSrc, source, damage, knockback, isCritical, extraInfo ?? "");
            Api.Events.RaiseBeforeEnemyDamaged(context);

            if (context.Cancel || context.Damage <= 0f)
            {
                __result = false;
                return false;
            }

            damage = context.Damage;
            knockback = context.Knockback;
            isCritical = context.IsCritical;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"BeforeEnemyDamaged failed: {e.Message}");
        }

        return true;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.TakeDamage))]
    [HarmonyPrefix]
    private static bool BeforePlayerTakeDamage(
        Player __instance,
        Vector2 src,
        ref float damage,
        ref bool ignoreDamageResistance)
    {
        if (!Api.Events.HasBeforePlayerDamagedHandlers)
            return true;

        if ((GameDebug.GodMode && !ignoreDamageResistance) || !__instance.canTakeDamage)
            return true;

        try
        {
            var context = new PlayerDamageContext(__instance, src, damage, ignoreDamageResistance);
            Api.Events.RaiseBeforePlayerDamaged(context);

            if (context.Cancel)
                return false;

            damage = context.Damage;
            ignoreDamageResistance = context.IgnoreDamageResistance;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"BeforePlayerDamaged failed: {e.Message}");
        }

        return true;
    }

    [HarmonyPatch(typeof(Enemy), nameof(Enemy.DestroyEnemy))]
    [HarmonyPrefix]
    private static void BeforeDestroyEnemy(Enemy __instance, out bool __state)
    {
        __state = !__instance.isDead && __instance.GameObject is not null;
    }

    [HarmonyPatch(typeof(Enemy), nameof(Enemy.DestroyEnemy))]
    [HarmonyPostfix]
    private static void AfterDestroyEnemy(Enemy __instance, Weapon? weaponSrc, Projectile? source, bool __state)
    {
        if (!__state || !__instance.isDead)
            return;

        try
        {
            Api.Events.RaiseEnemyDied(__instance, weaponSrc, source);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"EnemyDied failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(Enemy), "DropLoot")]
    [HarmonyPostfix]
    private static void AfterDropLoot(Enemy __instance)
    {
        if (!GameManager.RoundRunning || __instance.skipLoot || __instance.GameObject is null)
            return;

        ItemDropSpawner.RollEnemyDrops(__instance.EnemyType, __instance.GameObject.Position);
    }
}
