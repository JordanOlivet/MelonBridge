using System;
using System.Collections.Concurrent;
using MelonLoader;

namespace MelonBridge.Core;

/// Connects MelonLoader's logger to the bridge's log: one source per section, the melon's name (ADR-008).
public static class MelonLogging
{
    /// The source of lines MelonLoader writes without a section (a static call from outside any melon).
    public const string UnsectionedSource = "MelonLoader";

    public static void Connect(Func<string, ILoaderLog> sourceFor) => MelonLogger.Sink = new SectionSink(sourceFor);

    private sealed class SectionSink : ILogSink
    {
        private readonly Func<string, ILoaderLog> sourceFor;
        private readonly ConcurrentDictionary<string, ILoaderLog> sources = new(StringComparer.Ordinal);

        public SectionSink(Func<string, ILoaderLog> sourceFor)
        {
            this.sourceFor = sourceFor;
        }

        public void Msg(string? section, string text) => Source(section).LogInfo(text);

        public void Warning(string? section, string text) => Source(section).LogWarning(text);

        public void Error(string? section, string text) => Source(section).LogError(text);

        private ILoaderLog Source(string? section) => sources.GetOrAdd(section ?? UnsectionedSource, sourceFor);
    }
}
