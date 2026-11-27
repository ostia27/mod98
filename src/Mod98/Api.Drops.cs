using System;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

public static partial class Api
{
    public static T? SpawnItemDrop<T>(Vector2 position, bool dropOnSpawn = true, float scale = 1.25f)
        where T : ItemDrop, new() =>
        SpawnItemDrop(typeof(T), position, dropOnSpawn, scale) as T;

    public static ItemDrop? SpawnItemDrop(Type dropType, Vector2 position, bool dropOnSpawn = true, float scale = 1.25f)
    {
        try
        {
            if (dropType is null)
            {
                LogError($"{nameof(SpawnItemDrop)}: dropType is null");
                return null;
            }

            if (!typeof(ItemDrop).IsAssignableFrom(dropType))
            {
                LogError($"{nameof(SpawnItemDrop)}: '{dropType.FullName}' is not an ItemDrop");
                return null;
            }

            if (dropType.IsAbstract || dropType.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{nameof(SpawnItemDrop)}: '{dropType.FullName}' needs a public parameterless constructor");
                return null;
            }

            return ItemDropSpawner.Spawn(dropType, position, dropOnSpawn, scale);
        }
        catch (Exception e)
        {
            LogError($"{nameof(SpawnItemDrop)}('{dropType?.FullName}') failed: {e}");
            return null;
        }
    }

    public static bool RegisterEnemyDrop<T>(float chance, EnemyTypes? enemyType = null)
        where T : ItemDrop, new() =>
        RegisterEnemyDrop(typeof(T), chance, enemyType);

    public static bool RegisterEnemyDrop(Type dropType, float chance, EnemyTypes? enemyType = null)
    {
        try
        {
            if (!ItemDropSpawner.TryRegisterEnemyDrop(dropType, chance, enemyType, out string error))
            {
                LogError($"{nameof(RegisterEnemyDrop)}: {error}");
                return false;
            }

            LogInfo(enemyType is EnemyTypes target
                ? $"enemy drop '{dropType.FullName}' registered for {target} ({chance:P1})"
                : $"enemy drop '{dropType.FullName}' registered for all enemies ({chance:P1})");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterEnemyDrop)}('{dropType?.FullName}') failed: {e}");
            return false;
        }
    }
}
