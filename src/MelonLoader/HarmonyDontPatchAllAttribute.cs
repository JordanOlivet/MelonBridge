using System;

namespace MelonLoader;

/// On a mod's assembly: the bridge does not patch its Harmony classes automatically (ADR-010).
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class HarmonyDontPatchAllAttribute : Attribute
{
}
