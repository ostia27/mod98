using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors98.Shared.Items;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

internal static class ItemDropSpawner
{
    private readonly record struct EnemyDropEntry(Type DropType, float Chance, EnemyTypes? EnemyFilter);

    private const int DefaultRenderLayer = -55;

    private static readonly LazyStaticField<Dictionary<ItemIDs, Stack<ItemDrop>>> recycledField = new(
        typeof(ItemDropFactory),
        "recycledItemDrops",
        "item drops: ItemDropFactory.recycledItemDrops is unavailable; spawned drops will not reuse the pool");

    private static readonly LazyStaticField<Dictionary<ItemIDs, List<ItemDrop>>> activeField = new(
        typeof(ItemDropFactory),
        "activeItemDrops",
        "item drops: ItemDropFactory.activeItemDrops is unavailable");

    private static readonly List<EnemyDropEntry> enemyDrops = new();

    internal static bool TryRegisterEnemyDrop(Type? dropType, float chance, EnemyTypes? enemyType, out string error)
    {
        error = "";

        if (dropType is null)
        {
            error = "dropType is null";
            return false;
        }

        if (!typeof(ItemDrop).IsAssignableFrom(dropType))
        {
            error = $"'{dropType.FullName}' is not an ItemDrop";
            return false;
        }

        if (dropType.IsAbstract || dropType.GetConstructor(Type.EmptyTypes) is null)
        {
            error = $"'{dropType.FullName}' needs a public parameterless constructor";
            return false;
        }

        if (!(chance > 0f) || chance > 1f)
        {
            error = $"chance must be in (0, 1], got {chance}";
            return false;
        }

        if (enemyType is EnemyTypes target && !Enum.IsDefined(typeof(EnemyTypes), target) && !EnemyRegistry.IsRegistered(target))
        {
            error = $"enemyType '{target}' is neither a vanilla EnemyTypes value nor a registered custom enemy";
            return false;
        }

        enemyDrops.Add(new EnemyDropEntry(dropType, chance, enemyType));
        return true;
    }

    internal static ItemDrop? Spawn(Type dropType, Vector2 position, bool dropOnSpawn, float scale, int renderLayer = DefaultRenderLayer)
    {
        ItemDrop? recycled = TryPopRecycled(dropType);
        if (recycled is not null && recycled.GameObject is not null)
        {
            recycled.dropOnSpawn = dropOnSpawn;
            recycled.maxDropDistance = 40f;
            recycled.GameObject.Position = position;
            recycled.GameObject.Scale = scale;
            if (recycled.GameObject.GetBehavior<Sprite>() is Sprite sprite)
                sprite.RenderLayer = renderLayer;
            recycled.GameObject.Enable();
            recycled.Drop();
            TrackActive(recycled);
            return recycled;
        }

        if (Activator.CreateInstance(dropType) is not ItemDrop drop)
            return null;

        drop.dropOnSpawn = dropOnSpawn;

        string name = string.IsNullOrWhiteSpace(drop.ItemTitle) ? dropType.Name : drop.ItemTitle;
        var go = new GameObject(name);
        Rectangle rect = drop.SpriteRect;
        go.AddBehavior(new Sprite(go, drop.spriteID, rect.X, rect.Y, rect.Width, rect.Height, renderLayer));
        go.AddBehavior(drop);
        go.Position = position;
        go.Scale = scale;
        drop.Drop();
        TrackActive(drop);
        return drop;
    }

    internal static void RollEnemyDrops(EnemyTypes enemyType, Vector2 position)
    {
        if (enemyDrops.Count == 0)
            return;

        for (int i = 0; i < enemyDrops.Count; i++)
        {
            EnemyDropEntry entry = enemyDrops[i];
            if (entry.EnemyFilter is EnemyTypes filter && filter != enemyType)
                continue;

            try
            {
                if (RandomManager.Roll(entry.Chance))
                    Spawn(entry.DropType, position, dropOnSpawn: true, scale: 1.25f);
            }
            catch (Exception e)
            {
                Mod98Plugin.LogError($"enemy drop '{entry.DropType.FullName}' failed: {e.Message}");
            }
        }
    }

    private static ItemDrop? TryPopRecycled(Type dropType)
    {
        try
        {
            if (!ModItemRegistry.TryGetItemId(dropType, out ItemIDs itemId))
                return null;

            Dictionary<ItemIDs, Stack<ItemDrop>>? map = recycledField.GetValue();
            if (map is null || !map.TryGetValue(itemId, out Stack<ItemDrop>? stack) || stack.Count == 0)
                return null;

            return stack.Pop();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void TrackActive(ItemDrop drop)
    {
        try
        {
            Dictionary<ItemIDs, List<ItemDrop>>? map = activeField.GetValue();
            if (map is null)
                return;

            if (!map.TryGetValue(drop.ItemDropType, out List<ItemDrop>? list))
                map[drop.ItemDropType] = list = new List<ItemDrop>();

            list.Add(drop);
        }
        catch (Exception)
        {
        }
    }
}
