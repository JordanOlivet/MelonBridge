using System;
using System.Diagnostics;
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

    /// Logged under the calling melon's name, found on the stack, or under no section.
    public static void Msg(string txt) => WriteMsg(DefaultMelonColor, CallingMelon()?.Info.Name, txt);

    public static void Warning(string txt) => WriteWarning(CallingMelon()?.Info.Name, txt);

    public static void Error(string txt) => WriteError(CallingMelon()?.Info.Name, txt);

    private static void WriteMsg(ColorARGB sectionColor, string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Msg(section, text), section, text);
        Notify(MsgDrawingCallbackHandler, handler => handler(sectionColor, DefaultTextColor, section, text), nameof(MsgDrawingCallbackHandler));
    }

    private static void WriteWarning(string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Warning(section, text), section, text);
        Notify(WarningCallbackHandler, handler => handler(section, text), nameof(WarningCallbackHandler));
    }

    private static void WriteError(string? section, string? txt)
    {
        var text = txt ?? "null";
        Write(sink => sink.Error(section, text), section, text);
        Notify(ErrorCallbackHandler, handler => handler(section, text), nameof(ErrorCallbackHandler));
    }

    private static void Write(Action<ILogSink> write, string? section, string text)
    {
        if (Sink != null)
            write(Sink);
        else
            Console.WriteLine(section == null ? text : $"[{section}] {text}");
    }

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
                Sink?.Warning(null, $"A {eventName} subscriber threw, ignored: {error}");
            }
        }
    }

    /// The first melon whose assembly holds a method on the stack, as MelonLoader's stack walk does.
    private static MelonBase? CallingMelon()
    {
        foreach (var frame in new StackTrace(2, false).GetFrames())
        {
            var assembly = frame.GetMethod()?.DeclaringType?.Assembly;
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
