using System;
using System.Collections.Generic;
using MelonLoader.Preferences;
using Tomlet;
using Tomlet.Exceptions;
using Tomlet.Models;

namespace MelonLoader;

/// An entry of a category, untyped: what a settings screen walks (ModConfigurator).
public abstract class MelonPreferences_Entry
{
    private protected MelonPreferences_Entry(MelonPreferences_Category category, string identifier, string? displayName, string? description, bool isHidden, bool dontSaveDefault, ValueValidator? validator)
    {
        Category = category;
        Identifier = identifier;
        DisplayName = displayName ?? identifier;
        Description = description;
        IsHidden = isHidden;
        DontSaveDefault = dontSaveDefault;
        Validator = validator;
    }

    public string Identifier { get; }

    public string DisplayName { get; }

    public string? Description { get; }

    public bool IsHidden { get; }

    public bool DontSaveDefault { get; }

    public MelonPreferences_Category Category { get; }

    public ValueValidator? Validator { get; }

    public abstract object? BoxedValue { get; set; }

    public abstract Type GetReflectedType();

    public abstract string? GetDefaultValueAsString();

    public abstract void ResetToDefault();

    internal abstract bool IsDefault { get; }

    internal abstract void Load(TomlValue value);

    internal abstract TomlValue Save();
}

public class MelonPreferences_Entry<T> : MelonPreferences_Entry
{
    /// Raised with the old and the new value when the value changes, as in MelonLoader 0.7.3.
    public readonly MelonEvent<T, T> OnEntryValueChanged = new();

    private T value;

    internal MelonPreferences_Entry(MelonPreferences_Category category, string identifier, T defaultValue, string? displayName, string? description, bool isHidden, bool dontSaveDefault, ValueValidator? validator)
        : base(category, identifier, displayName, description, isHidden, dontSaveDefault, validator)
    {
        // The default is not passed through the validator: MelonLoader checks it instead (CreateEntry).
        value = defaultValue;
        DefaultValue = defaultValue;
    }

    public T DefaultValue { get; }

    public T Value
    {
        get => value;
        set
        {
            if (Validator != null)
                value = (T)Validator.EnsureValid(value!);
            if (EqualityComparer<T>.Default.Equals(this.value, value))
                return;
            var old = this.value;
            this.value = value;
            OnEntryValueChanged.Invoke(old, value);
        }
    }

    public override object? BoxedValue
    {
        get => Value;
        set => Value = (T)value!;
    }

    internal override bool IsDefault => EqualityComparer<T>.Default.Equals(Value, DefaultValue);

    public override Type GetReflectedType() => typeof(T);

    public override string? GetDefaultValueAsString() => DefaultValue?.ToString();

    public override void ResetToDefault() => Value = DefaultValue;

    internal override void Load(TomlValue raw)
    {
        try
        {
            Value = TomletMain.To<T>(raw);
        }
        catch (Exception error) when (error is TomlTypeMismatchException or TomlEnumParseException or TomlNoSuchValueException)
        {
            // MelonLoader keeps the value silently; the bridge says which entry kept it.
            MelonLogger.ReportFailure($"Preferences {Category.Identifier}.{Identifier}: the file's value {raw.SerializedValue} is not a {typeof(T).Name}, kept {Value}: {error.Message}");
        }
    }

    internal override TomlValue Save()
    {
        var raw = TomletMain.ValueFrom(Value!);
        raw.Comments.PrecedingComment = Description;
        return raw;
    }
}
