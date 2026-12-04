using System;

namespace MelonLoader;

/// The melon's identity, on the mod's assembly. Signatures follow MelonLoader 0.7.3.
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class MelonInfoAttribute : Attribute
{
    public MelonInfoAttribute(Type type, string name, string version, string author, string? downloadLink = null)
    {
        SystemType = type ?? throw new ArgumentNullException(nameof(type));
        // MelonLoader's defaults, which mods may print.
        Name = name ?? "UNKNOWN";
        Version = string.IsNullOrEmpty(version) ? "1.0.0" : version;
        Author = author ?? "UNKNOWN";
        DownloadLink = downloadLink;
    }

    public Type SystemType { get; }

    public string Name { get; }

    public string Version { get; }

    public string Author { get; }

    public string? DownloadLink { get; }
}
