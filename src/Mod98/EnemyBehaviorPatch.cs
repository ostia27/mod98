using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(EnemyFactory), "GetEnemyBehaviors")]
internal static class EnemyBehaviorPatch
{
    private static readonly HashSet<EnemyTypes> reportedFailures = new();

    [HarmonyPrefix]
    private static bool Prefix(EnemyTypes enemyType, ref List<EnemyBehavior> __result)
    {
        if (!EnemyRegistry.TryGetBehaviors(enemyType, out Func<IReadOnlyList<EnemyBehavior>>? create))
            return true;

        __result = Create(enemyType, create);
        return false;
    }

    private static List<EnemyBehavior> Create(EnemyTypes enemyType, Func<IReadOnlyList<EnemyBehavior>> create)
    {
        try
        {
            IReadOnlyList<EnemyBehavior>? behaviors = create();
            if (behaviors is null)
            {
                Report(enemyType, "Behaviors returned null");
                return new List<EnemyBehavior>();
            }

            var list = new List<EnemyBehavior>(behaviors.Count);
            for (int i = 0; i < behaviors.Count; i++)
                if (behaviors[i] is not null)
                    list.Add(behaviors[i]);

            return list;
        }
        catch (Exception e)
        {
            Report(enemyType, e.Message);
            return new List<EnemyBehavior>();
        }
    }

    private static void Report(EnemyTypes enemyType, string reason)
    {
        if (reportedFailures.Add(enemyType))
            Mod98Plugin.LogError($"enemy {enemyType}: Behaviors failed, the enemy spawns without behaviors: {reason}");
    }
}
