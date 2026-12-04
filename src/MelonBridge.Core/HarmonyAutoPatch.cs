using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MelonLoader;

namespace MelonBridge.Core;

/// MelonLoader 0.7.3's automatic patching: before OnInitializeMelon, every type of a mod's assembly goes
/// through the melon's Harmony instance, unless the assembly carries [HarmonyDontPatchAll] (ADR-010).
public sealed class HarmonyAutoPatch
{
    private readonly Func<MelonMod, Type, int> patchType;
    private readonly ILoaderLog log;

    /// `patchType` patches one type with the melon's instance and returns how many methods it patched:
    /// HarmonyX's class processor in the game, a recorder in the tests.
    public HarmonyAutoPatch(Func<MelonMod, Type, int> patchType, ILoaderLog log)
    {
        this.patchType = patchType;
        this.log = log;
    }

    public void Apply(IEnumerable<MelonMod> melons)
    {
        foreach (var melon in melons)
            Apply(melon);
    }

    private void Apply(MelonMod melon)
    {
        var assembly = melon.GetType().Assembly;
        if (assembly.GetCustomAttribute<HarmonyDontPatchAllAttribute>() != null)
        {
            log.LogInfo($"{melon.Info.Name}: not patched automatically ([HarmonyDontPatchAll])");
            return;
        }
        var patched = 0;
        foreach (var type in LoadableTypes(assembly))
        {
            try
            {
                patched += patchType(melon, type);
            }
            catch (Exception error)
            {
                // Harmony reports a patch it cannot apply with many exception types; MelonLoader logs it
                // through the melon's logger and goes on with the next type.
                melon.LoggerInstance.Error($"Failed to HarmonyInit PatchAll: {type.FullName}: {error}");
            }
        }
        log.LogInfo($"{melon.Info.Name}: Harmony patched {patched} method(s)");
    }

    /// The types that load, as MelonLoader's GetValidTypes: a type whose dependency is missing is skipped.
    private IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException error)
        {
            var missing = error.LoaderExceptions.Where(exception => exception != null).Select(exception => exception!.Message).Distinct();
            log.LogWarning($"{assembly.GetName().Name}: some types do not load and are not patched: {string.Join("; ", missing)}");
            return error.Types.Where(type => type != null)!;
        }
    }
}
