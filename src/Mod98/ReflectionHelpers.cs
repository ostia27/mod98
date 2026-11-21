using System;
using HarmonyLib;

namespace Mod98;

internal sealed class LazyFieldRef<TInstance, TField> where TInstance : class
{
    private readonly Func<AccessTools.FieldRef<TInstance, TField>?> resolver;
    private readonly string failureMessage;

    private AccessTools.FieldRef<TInstance, TField>? cached;
    private bool unavailable;

    internal LazyFieldRef(string fieldName, string failureMessage)
        : this(() => AccessTools.FieldRefAccess<TInstance, TField>(fieldName), failureMessage)
    {
    }

    internal LazyFieldRef(Func<AccessTools.FieldRef<TInstance, TField>?> resolver, string failureMessage)
    {
        this.resolver = resolver;
        this.failureMessage = failureMessage;
    }

    internal AccessTools.FieldRef<TInstance, TField>? Resolve()
    {
        if (cached is not null)
            return cached;

        if (unavailable)
            return null;

        try
        {
            cached = resolver();
        }
        catch (Exception e)
        {
            Disable(e.Message);
            return null;
        }

        if (cached is null)
        {
            Disable("FieldRefAccess returned null");
            return null;
        }

        return cached;
    }

    private void Disable(string reason)
    {
        unavailable = true;
        Mod98Plugin.LogError($"{failureMessage} ({reason})");
    }
}

internal sealed class LazyType
{
    private readonly string typeName;
    private readonly string failureMessage;

    private Type? cached;
    private bool unavailable;

    internal LazyType(string typeName, string failureMessage)
    {
        this.typeName = typeName;
        this.failureMessage = failureMessage;
    }

    internal Type? Resolve()
    {
        if (cached is not null)
            return cached;

        if (unavailable)
            return null;

        try
        {
            cached = AccessTools.TypeByName(typeName);
        }
        catch (Exception)
        {
            cached = null;
        }

        if (cached is null)
        {
            unavailable = true;
            Mod98Plugin.LogError(failureMessage);
            return null;
        }

        return cached;
    }
}

internal sealed class LazyStaticField<TField> where TField : class
{
    private readonly Type ownerType;
    private readonly string fieldName;
    private readonly string failureMessage;

    private System.Reflection.FieldInfo? field;
    private bool unavailable;

    internal LazyStaticField(Type ownerType, string fieldName, string failureMessage)
    {
        this.ownerType = ownerType;
        this.fieldName = fieldName;
        this.failureMessage = failureMessage;
    }

    internal TField? GetValue()
    {
        if (unavailable)
            return null;

        if (field is null)
        {
            field = AccessTools.Field(ownerType, fieldName);
            if (field is null)
            {
                unavailable = true;
                Mod98Plugin.LogError(failureMessage);
                return null;
            }
        }

        try
        {
            return field.GetValue(null) as TField;
        }
        catch (Exception e)
        {
            unavailable = true;
            Mod98Plugin.LogError($"{failureMessage} ({e.Message})");
            return null;
        }
    }
}
