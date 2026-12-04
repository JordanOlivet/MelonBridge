using System;

namespace MelonLoader;

/// The game a melon is written for. Compared as MelonLoader 0.7.3 does: ordinal, case-sensitive;
/// a missing, empty or "UNKNOWN" developer or name means any game.
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class MelonGameAttribute : Attribute
{
    private const string Unknown = "UNKNOWN";

    public MelonGameAttribute(string? developer = null, string? name = null)
    {
        Developer = developer;
        Name = name;
    }

    public string? Developer { get; }

    public string? Name { get; }

    public bool Universal => IsAny(Developer) || IsAny(Name);

    internal bool IsCompatible(string developer, string name) =>
        Universal || (string.Equals(Developer, developer, StringComparison.Ordinal) && string.Equals(Name, name, StringComparison.Ordinal));

    private static bool IsAny(string? value) => string.IsNullOrEmpty(value) || value == Unknown;
}
