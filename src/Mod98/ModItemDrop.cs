using System.Collections;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

public abstract class ModItemDrop : ItemDrop
{
    private static readonly LazyFieldRef<ItemDrop, IEnumerator?> activePickupRoutine = new(
        "ActivePickUpRoutine",
        "ModItemDrop: ItemDrop.ActivePickUpRoutine is unavailable; call ItemDropFactory.Return(this) in OnAcquire");

    protected ModItemDrop()
    {
    }

    public sealed override ItemIDs ItemDropType => ModItemRegistry.ItemId(GetType());

    public sealed override SpriteID spriteID => ModItemRegistry.DropSpriteFor(GetType()).Atlas;

    public sealed override Rectangle SpriteRect => ModItemRegistry.DropSpriteFor(GetType()).Rect;

    public override string ItemTitle => "";

    public override string ItemDescription => "";

    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());

    protected override void OnAcquire()
    {
    }

    public override void Update()
    {
        base.Update();

        if (!pickedUp || recycled)
            return;

        var getRoutine = activePickupRoutine.Resolve();
        if (getRoutine is not null && getRoutine(this) is null)
            ItemDropFactory.Return(this);
    }
}
