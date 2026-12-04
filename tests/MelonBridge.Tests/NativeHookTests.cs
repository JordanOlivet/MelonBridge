using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MelonBridge.Core;
using MelonLoader.NativeUtils;
using Xunit;

namespace MelonBridge.Tests;

/// Dobby lives in the game: the backend is a fake here, which hands back a real function pointer as the
/// trampoline so the hook's delegate can be called.
public class NativeHookTests
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int Original(int value);

    // A function pointer standing for the original function's trampoline; kept alive for the test's length.
    private static readonly Original Doubler = value => value * 2;
    private static readonly IntPtr DoublerPointer = Marshal.GetFunctionPointerForDelegate(Doubler);

    [Fact]
    public void Attach_hooks_once_and_gives_a_callable_trampoline()
    {
        SectionLogs.Connect();
        var attached = 0;
        NativeHookBackend.Connect((target, detour) =>
        {
            attached++;
            Assert.Equal((new IntPtr(0x1000), new IntPtr(0x2000)), (target, detour));
            return DoublerPointer;
        });
        var hook = new NativeHook<Original>(new IntPtr(0x1000), new IntPtr(0x2000));

        hook.Attach();
        hook.Attach();

        Assert.True(hook.IsHooked);
        Assert.Equal(1, attached);
        Assert.Equal(DoublerPointer, hook.TrampolineHandle);
        Assert.Equal(42, hook.Trampoline(21));
    }

    [Fact]
    public void A_hook_the_backend_refuses_stays_unhooked_and_is_reported()
    {
        var logs = SectionLogs.Connect();
        NativeHookBackend.Connect((_, _) => IntPtr.Zero);
        var hook = new NativeHook<Original>(new IntPtr(0x1000), new IntPtr(0x2000));

        hook.Attach();

        Assert.False(hook.IsHooked);
        Assert.Equal(IntPtr.Zero, hook.TrampolineHandle);
        Assert.Contains(logs.Lines, line => line.Contains("NativeHook<Original> of 0x1000: the native hook could not be attached", StringComparison.Ordinal));
    }

    [Fact]
    public void A_refused_attach_is_tried_again_by_the_next_call()
    {
        SectionLogs.Connect();
        var answers = new Queue<IntPtr>(new[] { IntPtr.Zero, DoublerPointer });
        NativeHookBackend.Connect((_, _) => answers.Dequeue());
        var hook = new NativeHook<Original>(new IntPtr(0x1000), new IntPtr(0x2000));

        hook.Attach();
        hook.Attach();

        Assert.True(hook.IsHooked);
        Assert.Equal(42, hook.Trampoline(21));
    }

    [Fact]
    public void A_zero_target_or_detour_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => new NativeHook<Original>(IntPtr.Zero, new IntPtr(0x2000)));
        Assert.Throws<ArgumentNullException>(() => new NativeHook<Original>(new IntPtr(0x1000), IntPtr.Zero));
    }
}
