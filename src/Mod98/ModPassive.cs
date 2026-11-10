using DesktopSurvivors.Items.Passives;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

/// <summary>
/// Base class for a passive that needs no hand-written <see cref="ItemID"/>, icon slot or reserved item id.
/// Register a concrete subclass with <see cref="Api.RegisterPassive{T}"/>; the id and icon slot come from
/// <see cref="ModItemRegistry"/>, the 32x32 icon from <see cref="Texture"/>.
/// </summary>
/// <remarks>
/// <see cref="PassiveItem.Title"/> and <see cref="PassiveItem.GetTargetStat"/> stay abstract, so the mod supplies
/// them. Everything else has a default and can be overridden: <see cref="IncreaseAmount"/> adds 1 to the target stat
/// per level, and <see cref="PassiveItem.GetMaxLevel"/> reports <see cref="BaseMaxLevel"/> plus the Dusty Plant
/// harvests.
/// </remarks>
public abstract class ModPassive : PassiveItem
{
    /// <summary>
    /// Creates the passive. <see cref="PassiveItem"/> has a protected parameterless constructor, so a subclass only
    /// needs the public parameterless constructor the game's <c>Activator.CreateInstance</c> requires.
    /// </summary>
    protected ModPassive()
    {
    }

    /// <inheritdoc/>
    public sealed override ItemIDs ItemID => ModItemRegistry.ItemId(GetType());

    /// <inheritdoc/>
    public sealed override int SpriteIndex => ModItemRegistry.PassiveIconSlot(GetType());

    /// <summary>Text shown on the level-up card and in the Library; empty by default.</summary>
    public override string Description => "";

    /// <summary>Level cap before Dusty Plant harvests; one level by default.</summary>
    public override int BaseMaxLevel => 1;

    /// <summary>Rarity the level-up pool weighs the passive with; 1 by default.</summary>
    public override float Rarity => 1f;

    /// <summary>True, so a newly registered passive takes part in the pool and the Discovery list.</summary>
    public override bool Obtained() => true;

    /// <summary>Amount added to <see cref="PassiveItem.GetTargetStat"/> per level; 1 by default.</summary>
    protected override float IncreaseAmount => 1f;

    /// <summary>False when <see cref="IncreaseAmount"/> is an absolute value; override it for a percentage.</summary>
    protected override bool IsPercentIncrease => false;

    /// <summary>
    /// Texture file relative to the mod DLL, by default <c>&lt;namespace with slashes&gt;/&lt;class name&gt;.png</c>.
    /// The image must be 32x32; a path without an extension gets <c>.png</c> appended.
    /// </summary>
    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());
}
