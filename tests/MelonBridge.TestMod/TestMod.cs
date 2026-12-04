using System;
using System.Collections.Generic;
using MelonLoader;

[assembly: MelonInfo(typeof(MelonBridge.TestMod.TestMod), "Test Mod", "1.2.3", "MelonBridge")]
[assembly: MelonGame("Funselektor", "over the hill")]

namespace MelonBridge.TestMod;

/// Records each callback it receives, so a test sees the order and the arguments.
public sealed class TestMod : MelonMod
{
    public List<string> Calls { get; } = new();

    public bool ThrowOnUpdate { get; set; }

    public override void OnInitializeMelon() => Calls.Add($"{nameof(OnInitializeMelon)} {Info.Name} {Info.Version} {Info.Author} registered={RegisteredMelons.Contains(this)}");

    public override void OnLateInitializeMelon() => Calls.Add(nameof(OnLateInitializeMelon));

    public override void OnUpdate()
    {
        if (ThrowOnUpdate)
            throw new InvalidOperationException("planted update failure");
        Calls.Add(nameof(OnUpdate));
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName) => Calls.Add($"{nameof(OnSceneWasLoaded)} {buildIndex} {sceneName}");

    public override void OnDeinitializeMelon() => Calls.Add(nameof(OnDeinitializeMelon));

    /// Runs code of another assembly from the mod's own frame, as a mod calling a library does.
    public static void Run(Action action) => action();

    /// MelonLogger's static calls from the mod's own code, which log under the mod's name.
    public static void LogStatically(string text)
    {
        MelonLogger.Msg(text);
        MelonLogger.Warning(text);
        MelonLogger.Error(text);
    }
}
