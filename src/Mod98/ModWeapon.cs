using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework.Audio;

namespace Mod98;

/// <summary>
/// Base class for a weapon that needs no hand-written <see cref="ItemID"/>, icon slot or reserved item id.
/// Register a concrete subclass with <see cref="Api.RegisterWeapon{T}"/>; the id and icon come from
/// <see cref="ModWeaponRegistry"/>, the texture from <see cref="Texture"/>.
/// </summary>
public abstract class ModWeapon : Weapon
{
    /// <summary>Loaded sounds and failed loads, so a shot does not hit the disk or the log every frame.</summary>
    private static readonly Dictionary<string, SoundEntry> Sounds = new(StringComparer.OrdinalIgnoreCase);

    private static readonly object SoundsLock = new();

    private sealed class SoundEntry
    {
        public SoundID Id;
        public SoundEffect? Sound;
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
    /// Plays a WAV file relative to the mod DLL. The first call loads the file, reserves a custom
    /// <see cref="SoundID"/> and registers it; later calls reuse the cached sound.
    /// A missing or unreadable file logs once and does nothing.
    /// </summary>
    /// <param name="path">Path relative to the mod DLL; <c>.wav</c> is appended when no extension is given.</param>
    /// <param name="volume">Playback volume, clamped to 0..1.</param>
    /// <param name="pitch">Playback pitch, clamped to -1..1.</param>
    /// <param name="pan">Playback pan, clamped to -1..1.</param>
    protected void PlaySound(string path, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            Mod98Plugin.LogError($"{GetType().FullName}: {nameof(PlaySound)} needs a sound path");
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
                cached = LoadSound(owner, relativePath);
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

    /// <summary>Resolves one sound, loading and registering it on first use; failures are cached as well.</summary>
    private static SoundEntry LoadSound(Assembly owner, string relativePath)
    {
        var entry = new SoundEntry { Failed = true };

        if (!FileExists(owner, relativePath))
        {
            Mod98Plugin.LogError(
                $"{nameof(ModWeapon)}: sound file not found: '{relativePath}' next to '{owner.GetName().Name}'");
            return entry;
        }

        SoundEffect? sound = Api.LoadSound(owner, relativePath);
        if (sound is null)
            return entry;

        SoundID id = Api.ReserveSoundId();
        if ((int)id < 0)
        {
            Mod98Plugin.LogError($"{nameof(ModWeapon)}: no custom sound id left for '{relativePath}'");
            return entry;
        }

        if (!Api.RegisterSound(id, sound))
            return entry;

        entry.Id = id;
        entry.Sound = sound;
        entry.Failed = false;
        return entry;
    }

    private static bool FileExists(Assembly owner, string relativePath)
    {
        try
        {
            string? directory = Path.GetDirectoryName(owner.Location);
            if (string.IsNullOrEmpty(directory))
                return false;

            return File.Exists(Path.GetFullPath(Path.Combine(directory, relativePath)));
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string CacheKey(Assembly owner, string relativePath) =>
        (string.IsNullOrEmpty(owner.Location) ? owner.GetName().Name : owner.Location) + "|" + relativePath;
}
