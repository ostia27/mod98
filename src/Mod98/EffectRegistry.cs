using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using DesktopSurvivors98.Shared.Behaviors.Environment.Chance;
using DesktopSurvivors98.Shared.Behaviors.Injections;

namespace Mod98;

/// <summary>Effect tables behind the <c>Register*Injection</c> and <see cref="Api.RegisterChanceEffect"/> methods.</summary>
internal static class EffectRegistry
{
    /// <summary>The three type lists <see cref="InjectionData"/> draws an injection from.</summary>
    internal enum InjectionSlot
    {
        Stat,
        Positive,
        Negative,
    }

    private const string PositiveChanceField = "positiveEffectTypes";
    private const string NegativeChanceField = "negativeEffectTypes";

    private static readonly HashSet<Type> registeredInjections = new();
    private static readonly HashSet<Type> registeredChanceEffects = new();

    private static FieldInfo? positiveChanceList;
    private static FieldInfo? negativeChanceList;
    private static bool chanceListsLookedUp;

    /// <summary>Validates the type against the base class of the slot and appends it to the game's list.</summary>
    internal static bool TryRegisterInjection(Type? effectType, InjectionSlot slot, out string error)
    {
        error = "";

        Type baseType = slot switch
        {
            InjectionSlot.Stat => typeof(StatInjectionEffect),
            InjectionSlot.Positive => typeof(PositiveInjectionEffect),
            _ => typeof(NegativeInjectionEffect),
        };

        if (effectType is null)
        {
            error = "type is null";
            return false;
        }

        if (!baseType.IsAssignableFrom(effectType))
        {
            error = $"'{effectType.FullName}' is not a {baseType.Name}";
            return false;
        }

        if (effectType.IsAbstract)
        {
            error = $"'{effectType.FullName}' is abstract, the game needs to create it";
            return false;
        }

        if (registeredInjections.Contains(effectType))
        {
            error = $"'{effectType.FullName}' is already registered";
            return false;
        }

        switch (slot)
        {
            case InjectionSlot.Stat:
                InjectionData.RegisterStatEffect(effectType);
                break;
            case InjectionSlot.Positive:
                InjectionData.RegisterPostitiveEffect(effectType);
                break;
            default:
                InjectionData.RegisterNegativeEffect(effectType);
                break;
        }

        registeredInjections.Add(effectType);
        return true;
    }

    /// <summary>Validates the type against the chance base class and appends it to the game's private list.</summary>
    internal static bool TryRegisterChanceEffect(Type? effectType, bool positive, out string error, out int poolSize)
    {
        error = "";
        poolSize = 0;

        Type baseType = positive ? typeof(ChanceEffect_Positive) : typeof(ChanceEffect_Negative);

        if (effectType is null)
        {
            error = "type is null";
            return false;
        }

        if (!baseType.IsAssignableFrom(effectType))
        {
            error = $"'{effectType.FullName}' is not a {baseType.Name}";
            return false;
        }

        if (effectType.IsAbstract)
        {
            error = $"'{effectType.FullName}' is abstract, the game needs to create it";
            return false;
        }

        if (effectType.GetConstructor(Type.EmptyTypes) is null)
        {
            error = $"'{effectType.FullName}' needs a public parameterless constructor";
            return false;
        }

        if (registeredChanceEffects.Contains(effectType))
        {
            error = $"'{effectType.FullName}' is already registered";
            return false;
        }

        if (!TryGetChanceList(positive, out List<Type>? list, out error))
            return false;

        if (list.Contains(effectType))
        {
            error = $"'{effectType.FullName}' is already registered";
            return false;
        }

        list.Add(effectType);
        registeredChanceEffects.Add(effectType);
        poolSize = list.Count;
        return true;
    }

    /// <summary>Reads the private list field once; a missing field is logged once and stays unusable.</summary>
    private static bool TryGetChanceList(bool positive, [NotNullWhen(true)] out List<Type>? list, out string error)
    {
        list = null;
        error = "";

        if (!chanceListsLookedUp)
        {
            chanceListsLookedUp = true;

            try
            {
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
                positiveChanceList = typeof(ChanceEffectManager).GetField(PositiveChanceField, flags);
                negativeChanceList = typeof(ChanceEffectManager).GetField(NegativeChanceField, flags);
            }
            catch (Exception e)
            {
                Mod98Plugin.LogError($"chance effect lists: reflection failed: {e.Message}");
            }

            if (positiveChanceList is null || negativeChanceList is null)
                Mod98Plugin.LogError(
                    $"chance effect lists: '{typeof(ChanceEffectManager).FullName}' has no {PositiveChanceField}/{NegativeChanceField} field, mod chance effects stay unused");
        }

        FieldInfo? field = positive ? positiveChanceList : negativeChanceList;
        if (field is null)
            return false; // already logged once

        try
        {
            list = field.GetValue(null) as List<Type>;
        }
        catch (Exception e)
        {
            error = $"cannot read the effect list: {e.Message}";
            return false;
        }

        if (list is null)
        {
            error = "the effect list is not initialized";
            return false;
        }

        return true;
    }
}
