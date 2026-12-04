using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using MelonBridge.Core;
using MelonLoader;
using MelonLoader.Logging;
using Xunit;

namespace MelonBridge.Tests;

public class MelonLoggerTests
{
    private static MelonMod LoadTestMod()
    {
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), new ListLog(), new GameIdentity("Funselektor", "over the hill"));
        return loader.Load(new[] { new ModFile("MelonBridge.TestMod.dll", File.ReadAllBytes(Modules.TestModPath)) }).Single();
    }

    [Fact]
    public void A_melon_s_LoggerInstance_logs_under_its_name_with_underscores()
    {
        var logs = SectionLogs.Connect();
        var melon = LoadTestMod();

        melon.LoggerInstance.Msg("hello");
        melon.LoggerInstance.Warning("careful");
        melon.LoggerInstance.Error("broken");

        Assert.Equal(new[] { "Test_Mod: info: hello", "Test_Mod: warning: careful", "Test_Mod: error: broken" }, logs.Lines);
    }

    [Fact]
    public void A_named_Instance_logs_under_its_name_with_underscores()
    {
        var logs = SectionLogs.Connect();

        new MelonLogger.Instance("Dynamic Weather").Msg("rain");

        Assert.Equal(new[] { "Dynamic_Weather: info: rain" }, logs.Lines);
    }

    [Fact]
    public void A_static_call_from_a_melon_logs_under_the_melon_s_name_and_from_elsewhere_under_no_section()
    {
        var logs = SectionLogs.Connect();
        var melon = LoadTestMod();

        melon.GetType().GetMethod("LogStatically")!.Invoke(null, new object[] { "from the mod" });
        MelonLogger.Msg("from the bridge");

        Assert.Equal(
            new[] { "Test Mod: info: from the mod", "Test Mod: warning: from the mod", "Test Mod: error: from the mod", $"{MelonLogging.UnsectionedSource}: info: from the bridge" },
            logs.Lines);
    }

    [Fact]
    public void A_static_call_takes_the_melon_of_the_caller_s_three_nearest_frames_only_as_MelonLoader_does()
    {
        var logs = SectionLogs.Connect();
        var melon = LoadTestMod();
        var run = melon.GetType().GetMethod("Run")!;

        run.Invoke(null, new object[] { (Action)(() => MelonLogger.Msg("near")) });
        run.Invoke(null, new object[] { (Action)FirstOfThree });

        Assert.Equal(new[] { "Test Mod: info: near", $"{MelonLogging.UnsectionedSource}: info: far" }, logs.Lines);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FirstOfThree() => SecondOfThree();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SecondOfThree() => ThirdOfThree();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThirdOfThree() => MelonLogger.Msg("far");

    [Fact]
    public void Each_section_gets_one_source()
    {
        var created = new List<string>();
        MelonLogging.Connect(section =>
        {
            created.Add(section);
            return new ListLog();
        });

        var logger = new MelonLogger.Instance("Elevation");
        logger.Msg("a");
        logger.Warning("b");
        new MelonLogger.Instance("Elevation").Error("c");

        Assert.Equal(new[] { "Elevation" }, created);
    }

    [Fact]
    public void Subscribers_receive_each_kind_of_line_with_MelonLoader_s_arguments()
    {
        SectionLogs.Connect();
        var received = new List<string>();
        void OnMsg(ColorARGB sectionColor, ColorARGB textColor, string? section, string text) =>
            received.Add($"msg {sectionColor == MelonLogger.DefaultMelonColor} {textColor == MelonLogger.DefaultTextColor} {section} {text}");
        void OnWarning(string? section, string text) => received.Add($"warning {section} {text}");
        void OnError(string? section, string text) => received.Add($"error {section} {text}");
        MelonLogger.MsgDrawingCallbackHandler += OnMsg;
        MelonLogger.WarningCallbackHandler += OnWarning;
        MelonLogger.ErrorCallbackHandler += OnError;
        try
        {
            var logger = new MelonLogger.Instance("Fast Travel");
            logger.Msg("a");
            logger.Warning("b");
            logger.Error(null!);
        }
        finally
        {
            MelonLogger.MsgDrawingCallbackHandler -= OnMsg;
            MelonLogger.WarningCallbackHandler -= OnWarning;
            MelonLogger.ErrorCallbackHandler -= OnError;
        }

        Assert.Equal(new[] { "msg True True Fast_Travel a", "warning Fast_Travel b", "error Fast_Travel null" }, received);
    }

    [Fact]
    public void A_subscriber_that_throws_costs_neither_the_line_nor_the_other_subscribers()
    {
        var logs = SectionLogs.Connect();
        var received = new List<string>();
        void Throwing(string? section, string text) => throw new InvalidOperationException("planted subscriber failure");
        void Recording(string? section, string text) => received.Add(text);
        MelonLogger.WarningCallbackHandler += Throwing;
        MelonLogger.WarningCallbackHandler += Recording;
        try
        {
            new MelonLogger.Instance("Wet World").Warning("puddle");
        }
        finally
        {
            MelonLogger.WarningCallbackHandler -= Throwing;
            MelonLogger.WarningCallbackHandler -= Recording;
        }

        Assert.Equal(new[] { "puddle" }, received);
        Assert.Equal("Wet_World: warning: puddle", logs.Lines[0]);
        Assert.Contains(logs.Lines, line => line.StartsWith($"{MelonLogging.UnsectionedSource}: warning: A WarningCallbackHandler subscriber threw, ignored", StringComparison.Ordinal));
    }
}
