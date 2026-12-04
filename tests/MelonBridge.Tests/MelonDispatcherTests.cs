using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using MelonLoader;
using Xunit;

namespace MelonBridge.Tests;

public class MelonDispatcherTests
{
    private static (MelonMod Melon, ListLog Log, MelonDispatcher Dispatcher) Loaded()
    {
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, new GameIdentity("Funselektor", "over the hill"));
        var melons = loader.Load(new[] { new ModFile("MelonBridge.TestMod.dll", File.ReadAllBytes(Modules.TestModPath)) });
        return (melons.Single(), log, new MelonDispatcher(melons));
    }

    private static List<string> Calls(MelonMod melon) => (List<string>)melon.GetType().GetProperty("Calls")!.GetValue(melon)!;

    [Fact]
    public void Each_callback_reaches_the_melon_with_its_arguments()
    {
        var (melon, _, dispatcher) = Loaded();

        dispatcher.Initialize();
        dispatcher.LateInitialize();
        dispatcher.SceneLoaded(2, "World");
        dispatcher.Update();
        dispatcher.LateUpdate();
        dispatcher.Gui();
        dispatcher.SceneUnloaded(2, "World");
        dispatcher.Deinitialize();

        // LateUpdate, OnGUI and OnSceneWasUnloaded are not overridden by the test mod: nothing to record.
        Assert.Equal(
            new[] { "OnInitializeMelon Test Mod 1.2.3 MelonBridge registered=True", "OnLateInitializeMelon", "OnSceneWasLoaded 2 World", "OnUpdate", "OnDeinitializeMelon" },
            Calls(melon));
    }

    [Fact]
    public void A_failing_callback_reaches_the_error_subscribers_as_under_MelonLoader()
    {
        SectionLogs.Connect();
        var (melon, _, dispatcher) = Loaded();
        melon.GetType().GetProperty("ThrowOnUpdate")!.SetValue(melon, true);
        var seen = new List<string>();
        void OnError(string? section, string text) => seen.Add($"{section}: {text.Split(Environment.NewLine)[0]}");
        MelonLogger.ErrorCallbackHandler += OnError;
        try
        {
            dispatcher.Update();
        }
        finally
        {
            MelonLogger.ErrorCallbackHandler -= OnError;
        }

        Assert.Equal(new[] { "Test_Mod: OnUpdate threw: System.InvalidOperationException: planted update failure" }, seen);
    }

    [Fact]
    public void A_melon_that_throws_does_not_stop_the_others()
    {
        SectionLogs.Connect();
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, new GameIdentity("Funselektor", "over the hill"));
        var bytes = File.ReadAllBytes(Modules.TestModPath);
        var melons = new[] { loader.Load(new[] { new ModFile("A.dll", bytes) }).Single(), loader.Load(new[] { new ModFile("B.dll", bytes) }).Single() };
        melons[0].GetType().GetProperty("ThrowOnUpdate")!.SetValue(melons[0], true);

        new MelonDispatcher(melons).Update();

        Assert.Equal(new[] { "OnUpdate" }, Calls(melons[1]));
    }

    [Fact]
    public void Only_the_melons_that_override_a_callback_are_called()
    {
        var (_, _, dispatcher) = Loaded();

        Assert.Equal(1, dispatcher.Listeners(nameof(MelonBase.OnUpdate)));
        Assert.Equal(0, dispatcher.Listeners(nameof(MelonBase.OnLateUpdate)));
    }

    [Fact]
    public void A_callback_that_throws_is_reported_through_the_melon_s_logger_once_in_full_then_every_thousandth_time()
    {
        var logs = SectionLogs.Connect();
        var (melon, _, dispatcher) = Loaded();
        melon.GetType().GetProperty("ThrowOnUpdate")!.SetValue(melon, true);

        for (var frame = 0; frame < MelonDispatcher.RepeatReportInterval; frame++)
            dispatcher.Update();

        var errors = logs.Lines.Where(line => line.StartsWith("Test_Mod: error: OnUpdate", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, errors.Count);
        Assert.Contains("planted update failure", errors[0], StringComparison.Ordinal);
        Assert.StartsWith($"Test_Mod: error: OnUpdate has thrown {MelonDispatcher.RepeatReportInterval} times", errors[1], StringComparison.Ordinal);
    }
}
