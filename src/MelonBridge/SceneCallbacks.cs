using System;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.SceneManagement;

namespace MelonBridge;

/// Scene loads and unloads, caught where MelonLoader 0.7.3 catches them: Unity's internal callbacks of SceneManager.
internal static class SceneCallbacks
{
    public static void Apply(Harmony harmony, ManualLogSource log)
    {
        // By its assembly-qualified name: AccessTools.TypeByName would scan every assembly, and HarmonyX warns
        // about the interop types it cannot load on the way.
        var sceneManager = Type.GetType("UnityEngine.SceneManagement.SceneManager, UnityEngine.CoreModule");
        if (sceneManager == null)
        {
            log.LogError("UnityEngine.SceneManagement.SceneManager not found: the mods get no scene callback");
            return;
        }
        Patch(harmony, sceneManager, "Internal_SceneLoaded", nameof(Loaded), log);
        Patch(harmony, sceneManager, "Internal_SceneUnloaded", nameof(Unloaded), log);
    }

    private static void Patch(Harmony harmony, Type sceneManager, string method, string prefix, ManualLogSource log)
    {
        var target = AccessTools.Method(sceneManager, method);
        if (target == null)
        {
            log.LogError($"{sceneManager.FullName}.{method} not found: the mods miss that scene callback");
            return;
        }
        try
        {
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(SceneCallbacks), prefix));
            log.LogInfo($"Scene callback hooked: {method}");
        }
        catch (Exception error)
        {
            // Harmony and Il2CppInterop report a failed patch with exceptions of their own; the mods keep the other callbacks.
            log.LogError($"Hooking {sceneManager.FullName}.{method} failed, the mods miss that scene callback: {error}");
        }
    }

    private static void Loaded(Scene __0) => UnityCallbacks.Dispatcher?.SceneLoaded(__0.buildIndex, __0.name);

    private static void Unloaded(Scene __0) => UnityCallbacks.Dispatcher?.SceneUnloaded(__0.buildIndex, __0.name);
}
