using System;
using System.Collections.Generic;
using System.Reflection;

using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

public abstract class ModWeapon : Weapon
{
    private static readonly Dictionary<string, SoundEntry> Sounds = new(StringComparer.OrdinalIgnoreCase);

    private static readonly object SoundsLock = new();

    private readonly record struct SoundEntry(SoundID Id, bool Failed);

    protected ModWeapon(WeaponStats stats) : base(stats)
    {
    }

    public sealed override ItemIDs ItemID => ModItemRegistry.ItemId(GetType());

    public sealed override int SpriteIndex => ModItemRegistry.WeaponIconSlot(GetType());

    public override string BaseDescription => "";

    public override float Rarity => 1f;

    public override bool Obtained() => true;

    public override EvolutionRequirement[] EvolutionRequirements => EvolutionRegistry.GetFor(GetType())!;

    public override string EvolvedTitle => Title + "+";

    public override string EvolvedDescription => BaseDescription;

    public virtual string LoreTitle => Title;

    public virtual string Lore => "";

    public virtual string LevelUpDescription => "";

    public virtual string AdditionalNotes => "";

    public override string GetLevelUpDescription() =>
        string.IsNullOrEmpty(LevelUpDescription) ? base.GetLevelUpDescription() : LevelUpDescription;

    public override string GetAdditionalNotes() =>
        string.IsNullOrEmpty(AdditionalNotes) ? base.GetAdditionalNotes() : AdditionalNotes;

    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());

    protected void PlaySound(string path, float volume = 1f, float pitch = 0f, float pan = 0f) =>
        PlayCustomSound(path, volume, pitch, pan);

    protected void PlayCustomSound(string path, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            Mod98Plugin.LogError($"{GetType().FullName}: {nameof(PlayCustomSound)} needs a sound path");
            return;
        }

        string relativePath = Api.EnsureExtension(path, ".wav");

        Assembly owner = GetType().Assembly;
        string key = CacheKey(owner, relativePath);

        SoundEntry entry;
        lock (SoundsLock)
        {
            if (!Sounds.TryGetValue(key, out SoundEntry cached))
            {
                SoundID id = Api.RegisterSound(owner, relativePath);
                cached = new SoundEntry(id, (int)id < 0);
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
