using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Behaviors.Projectile;
using DesktopSurvivors.Behaviors.Weapons;
using Microsoft.Xna.Framework;

namespace Mod98;

public sealed class EnemyDamageContext
{
    public EnemyDamageContext(
        Enemy enemy,
        Weapon? weapon,
        Projectile? projectile,
        float damage,
        float knockback,
        bool isCritical,
        string extraInfo)
    {
        Enemy = enemy;
        Weapon = weapon;
        Projectile = projectile;
        Damage = damage;
        Knockback = knockback;
        IsCritical = isCritical;
        ExtraInfo = extraInfo;
    }

    public Enemy Enemy { get; }
    public Weapon? Weapon { get; }
    public Projectile? Projectile { get; }
    public float Damage { get; set; }
    public float Knockback { get; set; }
    public bool IsCritical { get; set; }
    public string ExtraInfo { get; }
    public bool Cancel { get; set; }
}

public sealed class PlayerDamageContext
{
    public PlayerDamageContext(Player player, Vector2 source, float damage, bool ignoreDamageResistance)
    {
        Player = player;
        Source = source;
        Damage = damage;
        IgnoreDamageResistance = ignoreDamageResistance;
    }

    public Player Player { get; }
    public Vector2 Source { get; }
    public float Damage { get; set; }
    public bool IgnoreDamageResistance { get; set; }
    public bool Cancel { get; set; }
}
