# NativeHook contract (MelonLoader 0.7.3, read on GitHub)

- `NativeHook<T> where T : Delegate`. Members the two mods use: the constructor `(IntPtr target, IntPtr detour)`, `Attach`, `IsHooked`, `Trampoline`, `TrampolineHandle`.
- MelonLoader's `Attach` passes the target by pointer to the bootstrap's `NativeHookAttach`, which calls Dobby's hook-attach and writes the trampoline back. The trampoline delegate comes from `Marshal.GetDelegateForFunctionPointer`.
- When MelonLoader's detour sanity check fails, it returns early but still marks the hook hooked, its trampoline being the target. MelonBridge differs on purpose: it reports the refusal and leaves `IsHooked` false.
- BepInEx be.788 ships `BepInEx/core/dobby.dll`, exporting `DobbyHook`, `DobbyDestroy` and `DobbyPrepare`. Its `INativeDetour.Create<T>(IntPtr, T)` takes a managed delegate, so a native pointer would go native to managed and back: not used.
- Rejected: MonoMod native detours, another library than the one the mods were tested with.
