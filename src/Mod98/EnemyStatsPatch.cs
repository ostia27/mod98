using DesktopSurvivors.GameObjects.Factories;
using HarmonyLib;

namespace Mod98;

/// <summary>Returns the stats a mod registered for its enemy id; vanilla ids keep the original switch.</summary>
[HarmonyPatch(typeof(EnemyFactory), nameof(EnemyFactory.GetEnemyStats))]
internal static class EnemyStatsPatch
{
    [HarmonyPrefix]
    private static bool Prefix(EnemyTypes enemyType, ref EnemyStats __result)
    {
        if (!EnemyRegistry.TryGetStats(enemyType, out EnemyStats? stats))
            return true;

        __result = stats;
        return false;
    }
}
