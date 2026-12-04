using System;

namespace MelonLoader.Preferences;

/// Checks and corrects an entry's value, as MelonLoader 0.7.3's validators do.
public abstract class ValueValidator
{
    public abstract bool IsValid(object value);

    public abstract object EnsureValid(object value);
}

public interface IValueRange
{
    object MinValue { get; }

    object MaxValue { get; }
}

/// Clamps a value between two bounds.
public class ValueRange<T> : ValueValidator, IValueRange
    where T : IComparable
{
    public ValueRange(T minValue, T maxValue)
    {
        if (minValue.CompareTo(maxValue) >= 0)
            throw new ArgumentException($"Min value {minValue} must be less than max value {maxValue}", nameof(minValue));
        MinValue = minValue;
        MaxValue = maxValue;
    }

    public T MinValue { get; }

    public T MaxValue { get; }

    object IValueRange.MinValue => MinValue;

    object IValueRange.MaxValue => MaxValue;

    public override bool IsValid(object value) => MaxValue.CompareTo(value) >= 0 && MinValue.CompareTo(value) <= 0;

    public override object EnsureValid(object value)
    {
        if (MaxValue.CompareTo(value) < 0)
            return MaxValue;
        if (MinValue.CompareTo(value) > 0)
            return MinValue;
        return value;
    }
}
