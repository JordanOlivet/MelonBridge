using System;

namespace MelonLoader.Logging;

/// A color of MelonLoader's log, passed to MsgDrawingCallbackHandler. A struct, as in MelonLoader 0.7.3:
/// the mods' delegate signatures encode it as a value type.
public readonly struct ColorARGB : IEquatable<ColorARGB>
{
    private readonly uint value;

    private ColorARGB(uint value)
    {
        this.value = value;
    }

    internal static ColorARGB Cyan => new(0xFF00FFFF);

    internal static ColorARGB LightGray => new(0xFFD3D3D3);

    public static bool operator ==(ColorARGB left, ColorARGB right) => left.Equals(right);

    public static bool operator !=(ColorARGB left, ColorARGB right) => !left.Equals(right);

    public bool Equals(ColorARGB other) => value == other.value;

    public override bool Equals(object? obj) => obj is ColorARGB other && Equals(other);

    public override int GetHashCode() => (int)value;

    public override string ToString() => $"#{value:X8}";
}
