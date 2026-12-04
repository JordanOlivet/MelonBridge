using System;
using MelonLoader.NativeUtils;

namespace MelonBridge.Core;

/// Connects MelonLoader's NativeHook to the plugin's native detour library (ADR-011).
public static class NativeHookBackend
{
    /// `attach` hooks a target with a detour and returns the trampoline, or zero when it fails.
    public static void Connect(Func<IntPtr, IntPtr, IntPtr> attach) => NativeHooks.Backend = new Backend(attach);

    private sealed class Backend : INativeHookBackend
    {
        private readonly Func<IntPtr, IntPtr, IntPtr> attach;

        public Backend(Func<IntPtr, IntPtr, IntPtr> attach)
        {
            this.attach = attach;
        }

        public IntPtr Attach(IntPtr target, IntPtr detour) => attach(target, detour);
    }
}
