using System.Diagnostics;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using Xunit;
using Xunit.Abstractions;

namespace MelonBridge.Tests;

/// The per-frame dispatch, the hot path (CLAUDE.md, "Hot paths"): 13 melons, as many as the inventory, that
/// all override OnUpdate. Run on demand, not by the check: dotnet test -c Release --filter Category=Benchmark.
public class DispatchBenchmark
{
    private const int Melons = 13;
    private const int Frames = 1_000_000;

    private readonly ITestOutputHelper output;

    public DispatchBenchmark(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    [Trait("Category", "Benchmark")]
    public void Update_dispatch_cost_per_frame()
    {
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, new GameIdentity("Funselektor", "over the hill"));
        var bytes = File.ReadAllBytes(Modules.TestModPath);
        var melons = Enumerable.Range(0, Melons).Select(_ => loader.Load(new[] { new ModFile("MelonBridge.TestMod.dll", bytes) }).Single()).ToList();
        // The test mod records each call; the lists are cleared outside the timing's main cost.
        var calls = melons.Select(melon => (System.Collections.Generic.List<string>)melon.GetType().GetProperty("Calls")!.GetValue(melon)!).ToList();
        var dispatcher = new MelonDispatcher(melons, log);

        for (var frame = 0; frame < 10_000; frame++)
            dispatcher.Update();
        calls.ForEach(list => list.Clear());
        var stopwatch = Stopwatch.StartNew();
        for (var frame = 0; frame < Frames; frame++)
        {
            dispatcher.Update();
            if ((frame & 1023) == 0)
                calls.ForEach(list => list.Clear());
        }
        stopwatch.Stop();

        output.WriteLine($"{Melons} melons, {Frames} frames: {stopwatch.Elapsed.TotalMilliseconds * 1_000_000 / Frames:F1} ns per frame, {stopwatch.Elapsed.TotalMilliseconds * 1_000_000 / Frames / Melons:F1} ns per call");
    }
}
