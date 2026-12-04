using DesktopSurvivors.Items.Passives;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

public abstract class ModPassive : PassiveItem
{
    private float unusedStat;

    protected ModPassive()
    {
    }

    public sealed override ItemIDs ItemID => ModItemRegistry.ItemId(GetType());

    public sealed override int SpriteIndex => ModItemRegistry.PassiveIconSlot(GetType());

    public override string Description => "";

    public override int BaseMaxLevel => 1;

    public override float Rarity => 1f;

    public override bool Obtained() => true;

    protected override float IncreaseAmount => 1f;

    protected override bool IsPercentIncrease => false;

    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());

    protected override ref float GetTargetStat() => ref unusedStat;

    protected override void OnAcquired() => OnLevelUp(Level);

    protected virtual void OnLevelUp(int newLevel)
    {
    }

    protected internal virtual void OnReverted()
    {
    }
}
