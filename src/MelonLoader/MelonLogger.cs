using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using MelonLoader.Logging;

namespace MelonLoader;

/// MelonLoader 0.7.3's logger: a melon's own `Instance`, the static calls, and the callbacks other mods
/// subscribe to. Where the lines go is the bridge's choice: BepInEx's log, one source per section (ADR-008).
public static class MelonLogger
{
    internal static readonly ColorARGB DefaultMelonColor = ColorARGB.Cyan;
    internal static readonly ColorARGB DefaultTextColor = ColorARGB.LightGray;

    public static event Action<ColorARGB, ColorARGB, string?, string>? MsgDrawingCallbackHandler;

    public static event Action<string?, string>? WarningCallbackHandler;

    public static event Action<string?, string>? ErrorCallbackHandler;

    /// Set by the bridge before any mod loads.
    internal static ILogSink? Sink { get; set; }

    // Logged under the calling melon's name, found on the stack, or under no section. Not inlined: the
    // caller's frame must stay on the stack.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Msg(string txt) => WriteMsg(DefaultMelonColor, CallingMelon()?.Info.Name, txt);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Warning(string txt) => WriteWarning(CallingMelon()?.Info.Name, txt);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Error(string txt) => WriteError(CallingMelon()?.Info.Name, txt);

    private static void WriteMsg(ColorARGB sectionColor, string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Msg(section, text));
        Notify(MsgDrawingCallbackHandler, handler => handler(sectionColor, DefaultTextColor, section, text), nameof(MsgDrawingCallbackHandler));
    }

    private static void WriteWarning(string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Warning(section, text));
        Notify(WarningCallbackHandler, handler => handler(section, text), nameof(WarningCallbackHandler));
    }

    private static void WriteError(string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Error(section, text));
        Notify(ErrorCallbackHandler, handler => handler(section, text), nameof(ErrorCallbackHandler));
    }

    /// A failure of the bridge's own work for a mod (a subscriber that threw, a file that did not load).
    internal static void ReportFailure(string text) => ConnectedSink.Error(null, text);

    private static void Write(Action<ILogSink> write) => write(ConnectedSink);

    private static ILogSink ConnectedSink => Sink ?? throw new InvalidOperationException("MelonLogger was used before MelonBridge connected it to a log.");

    /// Each handler on its own: one mod's throwing handler must not cost the logging mod its call, nor the other handlers.
    private static void Notify<T>(T? handlers, Action<T> invoke, string eventName)
        where T : Delegate
    {
        if (handlers == null)
            return;
        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                invoke((T)handler);
            }
            catch (Exception error)
            {
                ConnectedSink.Warning(null, $"A {eventName} subscriber threw, ignored: {error}");
            }
        }
    }

    /// The melon of one of the caller's three nearest frames, as MelonLoader 0.7.3's stack walk
    /// looks (`MelonUtils.GetMelonFromStackTrace`): a call from deeper library code has no section.
    private static MelonBase? CallingMelon()
    {
        const int FramesLookedAt = 3;
        var self = typeof(MelonLogger).Assembly;
        var callerFrames = new StackTrace(false).GetFrames()
            .Select(frame => frame.GetMethod()?.DeclaringType?.Assembly)
            .SkipWhile(assembly => assembly == self)
            .Take(FramesLookedAt);
        foreach (var assembly in callerFrames)
        {
            if (assembly != null && MelonBase.ByAssembly(assembly) is { } melon)
                return melon;
        }
        return null;
    }

    /// A named logger. MelonLoader puts underscores for the spaces of its name.
    public sealed class Instance
    {
        private readonly string? name;
        private readonly ColorARGB color;

        public Instance(string name)
            : this(name, DefaultMelonColor)
        {
        }

        internal Instance(string? name, ColorARGB color)
        {
            this.name = name?.Replace(" ", "_", StringComparison.Ordinal);
            this.color = color;
        }

        public void Msg(string txt) => WriteMsg(color, name, txt);

        public void Warning(string txt) => WriteWarning(name, txt);

        public void Error(string txt) => WriteError(name, txt);
    }
}

/// Where the logger writes; the bridge connects BepInEx's log.
internal interface ILogSink
{
    void Msg(string? section, string text);

    void Warning(string? section, string text);

    void Error(string? section, string text);
}
