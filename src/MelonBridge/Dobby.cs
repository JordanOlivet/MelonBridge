using System;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;

namespace MelonBridge;

/// Dobby, the native hooking library MelonLoader uses, from the copy BepInEx ships in BepInEx/core (ADR-011).
internal static unsafe class Dobby
{
    // BepInEx names its copy after the platform it is packaged for.
    private static readonly string FileName = OperatingSystem.IsWindows() ? "dobby.dll" : "libdobby.so";

    private static delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr*, int> hook;

    /// When the library or its export is missing, NativeHook refuses to attach, with a log line each time.
    public static void Load(ManualLogSource log)
    {
        var path = Path.Combine(Paths.BepInExAssemblyDirectory, FileName);
        IntPtr library;
        try
        {
            library = NativeLibrary.Load(path);
        }
        // BadImageFormatException: a library of another architecture. Uncaught, it would cost every mod, not only the hooks.
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException)
        {
            log.LogError($"Dobby could not be loaded from {path}, the mods' native hooks cannot be attached: {error.Message}");
            return;
        }
        if (!NativeLibrary.TryGetExport(library, "DobbyHook", out var export))
        {
            log.LogError($"{path} has no DobbyHook export: the mods' native hooks cannot be attached");
            return;
        }
        hook = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr*, int>)export;
        log.LogInfo($"Native hooks through {path}");
    }

    /// The trampoline to the original function, or zero when Dobby refuses (it returns non-zero).
    public static IntPtr Attach(IntPtr target, IntPtr detour)
    {
        if (hook == null)
            return IntPtr.Zero;
        IntPtr trampoline;
        return hook(target, detour, &trampoline) == 0 ? trampoline : IntPtr.Zero;
    }
}
