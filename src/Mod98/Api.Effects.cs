using System;

using DesktopSurvivors98.Shared.Behaviors.Environment.Chance;
using DesktopSurvivors98.Shared.Behaviors.Injections;

namespace Mod98;

public static partial class Api
{
    /// <summary>Adds a <see cref="StatInjectionEffect"/> type to the pool an injection draws its stat effect from.</summary>
    /// <returns>false if the type is null, is not a <c>StatInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterStatInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterStatInjection), effectType, EffectRegistry.InjectionSlot.Stat);

    /// <summary>Generic form of <see cref="RegisterStatInjection(Type)"/>.</summary>
    public static bool RegisterStatInjection<T>() where T : StatInjectionEffect =>
        RegisterStatInjection(typeof(T));

    /// <summary>Adds a <see cref="PositiveInjectionEffect"/> type to the pool an injection draws its bonus effect from.</summary>
    /// <returns>false if the type is null, is not a <c>PositiveInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterPositiveInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterPositiveInjection), effectType, EffectRegistry.InjectionSlot.Positive);

    /// <summary>Generic form of <see cref="RegisterPositiveInjection(Type)"/>.</summary>
    public static bool RegisterPositiveInjection<T>() where T : PositiveInjectionEffect =>
        RegisterPositiveInjection(typeof(T));

    /// <summary>Adds a <see cref="NegativeInjectionEffect"/> type to the pool an injection draws its bonus effect from.</summary>
    /// <returns>false if the type is null, is not a <c>NegativeInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterNegativeInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterNegativeInjection), effectType, EffectRegistry.InjectionSlot.Negative);

    /// <summary>Generic form of <see cref="RegisterNegativeInjection(Type)"/>.</summary>
    public static bool RegisterNegativeInjection<T>() where T : NegativeInjectionEffect =>
        RegisterNegativeInjection(typeof(T));

    private static bool RegisterInjection(string caller, Type? effectType, EffectRegistry.InjectionSlot slot)
    {
        try
        {
            if (!EffectRegistry.TryRegisterInjection(effectType, slot, out string error))
            {
                LogError($"{caller}: {error}");
                return false;
            }

            LogInfo($"{slot.ToString().ToLowerInvariant()} injection registered: {effectType!.FullName}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{caller}: '{effectType?.FullName}' failed: {e}");
            return false;
        }
    }

    /// <summary>Adds a <c>ChanceEffect_Positive</c> or <c>ChanceEffect_Negative</c> type to the pool a chance room draws from.</summary>
    /// <returns>false if the type is null, is not of the matching base class, is abstract, is already registered, or the game has no effect list.</returns>
    public static bool RegisterChanceEffect(Type effectType, bool positive)
    {
        try
        {
            if (!EffectRegistry.TryRegisterChanceEffect(effectType, positive, out string error, out int poolSize))
            {
                if (error.Length > 0)
                    LogError($"{nameof(RegisterChanceEffect)}: {error}");

                return false;
            }

            LogInfo($"{(positive ? "positive" : "negative")} chance effect registered: {effectType.FullName}, pool size {poolSize}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterChanceEffect)}('{effectType?.FullName}') failed: {e}");
            return false;
        }
    }

    /// <summary>Generic form of <see cref="RegisterChanceEffect(Type, bool)"/>.</summary>
    public static bool RegisterChanceEffect<T>(bool positive) where T : ChanceEffect =>
        RegisterChanceEffect(typeof(T), positive);
}
