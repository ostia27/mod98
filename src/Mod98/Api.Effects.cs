using System;

using DesktopSurvivors98.Shared.Behaviors.Environment.Chance;
using DesktopSurvivors98.Shared.Behaviors.Injections;

namespace Mod98;

public static partial class Api
{
    public static bool RegisterStatInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterStatInjection), effectType, EffectRegistry.InjectionSlot.Stat);

    public static bool RegisterStatInjection<T>() where T : StatInjectionEffect =>
        RegisterStatInjection(typeof(T));

    public static bool RegisterPositiveInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterPositiveInjection), effectType, EffectRegistry.InjectionSlot.Positive);

    public static bool RegisterPositiveInjection<T>() where T : PositiveInjectionEffect =>
        RegisterPositiveInjection(typeof(T));

    public static bool RegisterNegativeInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterNegativeInjection), effectType, EffectRegistry.InjectionSlot.Negative);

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

    public static bool RegisterChanceEffect<T>(bool positive) where T : ChanceEffect =>
        RegisterChanceEffect(typeof(T), positive);
}
