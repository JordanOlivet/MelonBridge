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
        var sceneManager = AccessTools.TypeByName("UnityEngine.SceneManagement.SceneManager")
            ?? throw new MissingMemberException("UnityEngine.SceneManagement.SceneManager");
        Patch(harmony, sceneManager, "Internal_SceneLoaded", nameof(Loaded));
        Patch(harmony, sceneManager, "Internal_SceneUnloaded", nameof(Unloaded));
        log.LogInfo("Scene callbacks hooked");
    }

    private static void Patch(Harmony harmony, Type sceneManager, string method, string prefix)
    {
        var target = AccessTools.Method(sceneManager, method) ?? throw new MissingMethodException(sceneManager.FullName, method);
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(SceneCallbacks), prefix));
    }

    private static void Loaded(Scene __0) => UnityCallbacks.Dispatcher?.SceneLoaded(__0.buildIndex, __0.name);

    private static void Unloaded(Scene __0) => UnityCallbacks.Dispatcher?.SceneUnloaded(__0.buildIndex, __0.name);
}
