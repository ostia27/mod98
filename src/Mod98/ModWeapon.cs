using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

/// <summary>
/// Base class for a weapon that needs no hand-written <see cref="ItemID"/>, icon slot or reserved item id.
/// Register a concrete subclass with <see cref="Api.RegisterWeapon{T}"/>; the id and icon come from
/// <see cref="ModWeaponRegistry"/>, the texture from <see cref="Texture"/>.
/// </summary>
public abstract class ModWeapon : Weapon
{
    /// <summary>Registered sound ids and failed registrations, so a shot does not hit the disk or the log every frame.</summary>
    private static readonly Dictionary<string, SoundEntry> Sounds = new(StringComparer.OrdinalIgnoreCase);

    private static readonly object SoundsLock = new();

    private sealed class SoundEntry
    {
        public SoundID Id;
        public bool Failed;
    }

    /// <summary>Creates the weapon with its stats; the game pool needs a public parameterless constructor in the subclass.</summary>
    /// <param name="stats">Base stats the game scales with levels.</param>
    protected ModWeapon(WeaponStats stats) : base(stats)
    {
    }

    /// <inheritdoc/>
    public sealed override ItemIDs ItemID => ModWeaponRegistry.ItemId(GetType());

    /// <inheritdoc/>
    public sealed override int SpriteIndex => ModWeaponRegistry.IconSlot(GetType());

    /// <inheritdoc/>
    public override string BaseDescription => "";

    /// <inheritdoc/>
    public override float Rarity => 1f;

    /// <inheritdoc/>
    public override bool Obtained() => true;

    /// <inheritdoc/>
    public override EvolutionRequirement[] EvolutionRequirements => Array.Empty<EvolutionRequirement>();

    /// <inheritdoc/>
    public override string EvolvedTitle => Title + "+";

    /// <inheritdoc/>
    public override string EvolvedDescription => BaseDescription;

    /// <summary>Title of the Library entry; defaults to <see cref="Weapon.Title"/>.</summary>
    public virtual string LoreTitle => Title;

    /// <summary>Text of the Library entry; an empty value means the weapon gets no Library entry.</summary>
    public virtual string Lore => "";

    /// <summary>Text shown on the level-up card; an empty value falls back to the game's text.</summary>
    public virtual string LevelUpDescription => "";

    /// <summary>Text appended to the weapon stats view; an empty value falls back to the game's text.</summary>
    public virtual string AdditionalNotes => "";

    /// <inheritdoc/>
    public override string GetLevelUpDescription() =>
        string.IsNullOrEmpty(LevelUpDescription) ? base.GetLevelUpDescription() : LevelUpDescription;

    /// <inheritdoc/>
    public override string GetAdditionalNotes() =>
        string.IsNullOrEmpty(AdditionalNotes) ? base.GetAdditionalNotes() : AdditionalNotes;

    /// <summary>
    /// Texture file relative to the mod DLL, by default <c>&lt;namespace with slashes&gt;/&lt;class name&gt;.png</c>.
    /// A path without an extension gets <c>.png</c> appended.
    /// </summary>
    public virtual string Texture
    {
        get
        {
            Type type = GetType();
            string name = type.Name;
            string path = string.IsNullOrEmpty(type.Namespace) ? name : type.Namespace.Replace('.', '/') + "/" + name;

            return Path.HasExtension(path) ? path : path + ".png";
        }
    }

    /// <summary>
    /// Plays a WAV file relative to the mod DLL. Kept as the original entry point; forwards to
    /// <see cref="PlayCustomSound(string, float, float, float)"/>.
    /// </summary>
    /// <param name="path">Path relative to the mod DLL; <c>.wav</c> is appended when no extension is given.</param>
    /// <param name="volume">Playback volume, clamped to 0..1.</param>
    /// <param name="pitch">Playback pitch, clamped to -1..1.</param>
    /// <param name="pan">Playback pan, clamped to -1..1.</param>
    protected void PlaySound(string path, float volume = 1f, float pitch = 0f, float pan = 0f) =>
        PlayCustomSound(path, volume, pitch, pan);

    /// <summary>
    /// Plays a WAV file relative to the mod DLL. The first call loads the file and registers a custom
    /// <see cref="SoundID"/> through <see cref="Api.RegisterSound(Assembly, string)"/>; later calls reuse the
    /// cached id. A missing or unreadable file is logged and cached too, so it is reported once.
    /// </summary>
    /// <param name="path">Path relative to the mod DLL; <c>.wav</c> is appended when no extension is given.</param>
    /// <param name="volume">Playback volume, clamped to 0..1.</param>
    /// <param name="pitch">Playback pitch, clamped to -1..1.</param>
    /// <param name="pan">Playback pan, clamped to -1..1.</param>
    protected void PlayCustomSound(string path, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            Mod98Plugin.LogError($"{GetType().FullName}: {nameof(PlayCustomSound)} needs a sound path");
            return;
        }

        string relativePath = Path.HasExtension(path) ? path : path + ".wav";

        Assembly owner = GetType().Assembly;
        string key = CacheKey(owner, relativePath);

        SoundEntry entry;
        lock (SoundsLock)
        {
            if (!Sounds.TryGetValue(key, out SoundEntry? cached))
            {
                SoundID id = Api.RegisterSound(owner, relativePath);
                cached = new SoundEntry { Id = id, Failed = (int)id < 0 };
                Sounds[key] = cached;
            }

            entry = cached;
        }

        if (entry.Failed)
            return;

        try
        {
            SoundPlayer.PlaySound(
                entry.Id,
                Math.Clamp(volume, 0f, 1f),
                Math.Clamp(pitch, -1f, 1f),
                Math.Clamp(pan, -1f, 1f));
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{GetType().FullName}: playing '{relativePath}' failed: {e.Message}");
        }
    }

    private static string CacheKey(Assembly owner, string relativePath) =>
        (string.IsNullOrEmpty(owner.Location) ? owner.GetName().Name : owner.Location) + "|" + relativePath;
}
