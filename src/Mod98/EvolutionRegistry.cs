using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Items.Passives;

namespace Mod98;

internal static class EvolutionRegistry
{
    private static readonly Dictionary<Type, List<EvolutionRequirement>> byWeapon = new();

    internal static IReadOnlyDictionary<Type, List<EvolutionRequirement>> All => byWeapon;

    internal static bool TryRegister(Type? weaponType, EvolutionRequirement[]? requirements, out string error)
    {
        error = "";

        if (weaponType is null)
        {
            error = "weaponType is null";
            return false;
        }

        if (!typeof(Weapon).IsAssignableFrom(weaponType) || weaponType.IsAbstract)
        {
            error = $"'{weaponType.FullName}' is not a concrete Weapon";
            return false;
        }

        if (requirements is null || requirements.Length == 0)
        {
            error = $"weapon '{weaponType.FullName}': at least one EvolutionRequirement is required";
            return false;
        }

        for (int i = 0; i < requirements.Length; i++)
        {
            EvolutionRequirement req = requirements[i];
            if (req.requiredItemType is null)
            {
                error = $"weapon '{weaponType.FullName}': requirement {i} has a null requiredItemType";
                return false;
            }

            Type expected = req.Category == EvolutionRequirement.ItemCategory.Passive
                ? typeof(PassiveItem)
                : typeof(Weapon);

            if (!expected.IsAssignableFrom(req.requiredItemType))
            {
                error = $"weapon '{weaponType.FullName}': '{req.requiredItemType.FullName}' is not a {expected.Name}";
                return false;
            }
        }

        if (!byWeapon.TryGetValue(weaponType, out List<EvolutionRequirement>? list))
            byWeapon[weaponType] = list = new List<EvolutionRequirement>();

        foreach (EvolutionRequirement req in requirements)
        {
            bool exists = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Category == req.Category && list[i].requiredItemType == req.requiredItemType)
                {
                    list[i] = req;
                    exists = true;
                    break;
                }
            }

            if (!exists)
                list.Add(req);
        }

        return true;
    }

    internal static EvolutionRequirement[] GetFor(Type weaponType) =>
        byWeapon.TryGetValue(weaponType, out List<EvolutionRequirement>? list)
            ? list.ToArray()
            : Array.Empty<EvolutionRequirement>();

    internal static bool TryGet(Type weaponType, out List<EvolutionRequirement>? requirements) =>
        byWeapon.TryGetValue(weaponType, out requirements) && requirements.Count > 0;
}
