using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MelonLoader;

namespace MelonBridge.Core;

/// Runs the melons' lifecycle callbacks. A callback that throws is reported through the melon's own
/// logger, so the error callbacks other mods subscribe to see it, and the others still run; the melon stays
/// loaded, as under MelonLoader 0.7.3.
public sealed class MelonDispatcher
{
    // A repeating callback that keeps failing is reported in full once, then once every this many failures.
    internal const int RepeatReportInterval = 1000;

    private readonly Callback initialize;
    private readonly Callback lateInitialize;
    private readonly Callback update;
    private readonly Callback lateUpdate;
    private readonly Callback gui;
    private readonly Callback deinitialize;
    private readonly Callback sceneLoaded;
    private readonly Callback sceneUnloaded;

    public MelonDispatcher(IReadOnlyList<MelonMod> melons)
    {
        initialize = new Callback(melons, nameof(MelonBase.OnInitializeMelon));
        lateInitialize = new Callback(melons, nameof(MelonBase.OnLateInitializeMelon));
        update = new Callback(melons, nameof(MelonBase.OnUpdate));
        lateUpdate = new Callback(melons, nameof(MelonBase.OnLateUpdate));
        gui = new Callback(melons, nameof(MelonBase.OnGUI));
        deinitialize = new Callback(melons, nameof(MelonBase.OnDeinitializeMelon));
        sceneLoaded = new Callback(melons, nameof(MelonMod.OnSceneWasLoaded), typeof(int), typeof(string));
        sceneUnloaded = new Callback(melons, nameof(MelonMod.OnSceneWasUnloaded), typeof(int), typeof(string));
    }

    public void Initialize() => Run(initialize, melon => melon.OnInitializeMelon());

    public void LateInitialize() => Run(lateInitialize, melon => melon.OnLateInitializeMelon());

    public void Update() => Run(update, melon => melon.OnUpdate());

    public void LateUpdate() => Run(lateUpdate, melon => melon.OnLateUpdate());

    public void Gui() => Run(gui, melon => melon.OnGUI());

    public void Deinitialize() => Run(deinitialize, melon => melon.OnDeinitializeMelon());

    public void SceneLoaded(int buildIndex, string sceneName) => Run(sceneLoaded, melon => melon.OnSceneWasLoaded(buildIndex, sceneName));

    public void SceneUnloaded(int buildIndex, string sceneName) => Run(sceneUnloaded, melon => melon.OnSceneWasUnloaded(buildIndex, sceneName));

    /// How many melons a callback calls: those that override it.
    internal int Listeners(string callbackName) => new[] { initialize, lateInitialize, update, lateUpdate, gui, deinitialize, sceneLoaded, sceneUnloaded }
        .Single(callback => callback.Name == callbackName).Melons.Length;

    private static void Run(Callback callback, Action<MelonMod> call)
    {
        // Only the melons that override the callback are called: the per-frame ones run every frame.
        var melons = callback.Melons;
        for (var index = 0; index < melons.Length; index++)
        {
            try
            {
                call(melons[index]);
            }
            catch (Exception error)
            {
                // A mod's code may throw anything; one mod's failure must not stop the others or the game.
                Report(callback, index, error);
            }
        }
    }

    private static void Report(Callback callback, int index, Exception error)
    {
        var failures = ++callback.Failures[index];
        var melon = callback.Melons[index];
        if (failures == 1)
            melon.LoggerInstance.Error($"{callback.Name} threw: {error}");
        else if (failures % RepeatReportInterval == 0)
            melon.LoggerInstance.Error($"{callback.Name} has thrown {failures} times, last: {error.GetType().Name}: {error.Message}");
    }

    private sealed class Callback
    {
        public Callback(IEnumerable<MelonMod> melons, string name, params Type[] parameters)
        {
            Name = name;
            Melons = melons.Where(melon => Overrides(melon, name, parameters)).ToArray();
            Failures = new int[Melons.Length];
        }

        public string Name { get; }

        public MelonMod[] Melons { get; }

        public int[] Failures { get; }

        private static bool Overrides(MelonMod melon, string name, Type[] parameters)
        {
            var method = melon.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, parameters, null);
            return method != null && method.DeclaringType != typeof(MelonBase) && method.DeclaringType != typeof(MelonMod);
        }
    }
}
