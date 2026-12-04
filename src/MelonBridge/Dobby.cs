using System;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;

namespace MelonBridge;

/// Dobby, the native hooking library MelonLoader uses, from the copy BepInEx ships in BepInEx/core (ADR-011).
internal static unsafe class Dobby
{
    private static delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr*, int> hook;

    /// False when the library or its export is missing: NativeHook then refuses to attach, with a log line.
    public static bool Load(ManualLogSource log)
    {
        var path = Path.Combine(Paths.BepInExAssemblyDirectory, "dobby.dll");
        if (!NativeLibrary.TryLoad(path, out var library) || !NativeLibrary.TryGetExport(library, "DobbyHook", out var export))
        {
            log.LogError($"Dobby not found at {path}: the mods' native hooks cannot be attached");
            return false;
        }
        hook = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr*, int>)export;
        log.LogInfo($"Native hooks through {path}");
        return true;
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
