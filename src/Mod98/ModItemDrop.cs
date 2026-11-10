using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>
/// Base class for an <see cref="ItemDrop"/> that needs no hand-written <see cref="ItemDropType"/> or reserved item id.
/// Register a concrete subclass with <see cref="Api.RegisterItemDrop{T}"/>; the id and the sprite come from
/// <see cref="ModItemRegistry"/>.
/// </summary>
/// <remarks>
/// <para>
/// The game creates the in-world sprite of a vanilla drop in <c>ItemDropFactory</c>, which only knows vanilla types;
/// a mod spawns its own object and adds its own <c>Sprite</c> behavior, so <see cref="spriteID"/> and
/// <see cref="SpriteRect"/> only feed the Discovery entry and are free for the mod to reuse for that sprite.
/// </para>
/// <para>
/// A custom <see cref="Texture"/> is appended to the passive icon atlas, the 32x32 atlas
/// <see cref="Api.RegisterPassiveIcon(Color[], int, int)"/> already extends, and served through the existing
/// <c>GetSprite</c> extension. Without a usable texture the pair falls back to the vanilla 48x48 cell of
/// <c>Spr_Common_Items</c> that <c>ItemDropFactory</c> uses for the Key drop.
/// </para>
/// </remarks>
public abstract class ModItemDrop : ItemDrop
{
    /// <summary>
    /// Creates the drop. <see cref="ItemDrop"/> has a protected parameterless constructor, so a subclass only needs
    /// the public parameterless constructor the game's <c>Activator.CreateInstance</c> requires.
    /// </summary>
    protected ModItemDrop()
    {
    }

    /// <inheritdoc/>
    public sealed override ItemIDs ItemDropType => ModItemRegistry.ItemId(GetType());

    /// <inheritdoc/>
    public sealed override SpriteID spriteID => ModItemRegistry.DropSpriteFor(GetType()).Atlas;

    /// <inheritdoc/>
    public sealed override Rectangle SpriteRect => ModItemRegistry.DropSpriteFor(GetType()).Rect;

    /// <summary>Name of the Discovery entry; empty by default, so set a unique title.</summary>
    public override string ItemTitle => "";

    /// <summary>Text of the Discovery entry; empty by default.</summary>
    public override string ItemDescription => "";

    /// <summary>Called once the drop reaches the cursor; the default does nothing.</summary>
    protected override void OnAcquire()
    {
    }

    /// <summary>
    /// Optional 32x32 texture relative to the mod DLL, by default
    /// <c>&lt;namespace with slashes&gt;/&lt;class name&gt;.png</c>. A missing file is not an error: the vanilla cell is
    /// used then. A path without an extension gets <c>.png</c> appended.
    /// </summary>
    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());
}
