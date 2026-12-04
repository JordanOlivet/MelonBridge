using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MelonLoader.NativeUtils;

/// A detour of a native function, as MelonLoader 0.7.3's: the bridge attaches it with Dobby, the library
/// MelonLoader uses, through a backend the plugin sets (ADR-011). Only the members a mod uses exist.
public class NativeHook<T>
    where T : Delegate
{
    // The trampolines' delegates live as long as the process, as MelonLoader keeps them.
    private static readonly List<Delegate> KeptAlive = new();

    private readonly IntPtr target;
    private readonly IntPtr detour;

    public NativeHook(IntPtr target, IntPtr detour)
    {
        if (target == IntPtr.Zero)
            throw new ArgumentNullException(nameof(target));
        if (detour == IntPtr.Zero)
            throw new ArgumentNullException(nameof(detour));
        this.target = target;
        this.detour = detour;
    }

    public bool IsHooked { get; private set; }

    /// The original function, to be called from the detour.
    public T Trampoline { get; private set; } = null!;

    public IntPtr TrampolineHandle { get; private set; }

    /// Hooks the target. A second call does nothing once hooked. When the backend refuses, the hook stays
    /// unhooked, the failure is logged and a later call tries again: MelonLoader marks it hooked anyway, the
    /// bridge lets the mod see IsHooked false.
    public void Attach()
    {
        if (IsHooked)
            return;
        var backend = NativeHooks.Backend ?? throw new InvalidOperationException("NativeHook used before MelonBridge set its native hook backend.");
        var trampoline = backend.Attach(target, detour);
        if (trampoline == IntPtr.Zero)
        {
            MelonLogger.ReportFailure($"NativeHook<{typeof(T).Name}> of 0x{target.ToInt64():X}: the native hook could not be attached");
            return;
        }
        TrampolineHandle = trampoline;
        Trampoline = Marshal.GetDelegateForFunctionPointer<T>(trampoline);
        lock (KeptAlive)
            KeptAlive.Add(Trampoline);
        IsHooked = true;
    }
}

/// Attaches native hooks; Dobby in the game, a fake in the tests.
internal interface INativeHookBackend
{
    /// The trampoline to the original function, or zero when the hook could not be attached.
    IntPtr Attach(IntPtr target, IntPtr detour);
}

internal static class NativeHooks
{
    internal static INativeHookBackend? Backend { get; set; }
}
