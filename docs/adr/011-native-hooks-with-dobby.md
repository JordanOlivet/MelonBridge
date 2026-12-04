# ADR-011 — NativeHook attaches through the Dobby that BepInEx ships

**Date**: 2026-12-04 · **Status**: accepted

Two inventoried mods, DynamicWeather and GunthersPlus, detour native functions with MelonLoader's `NativeHook<T>`: they give it the target's address and a function pointer to their detour, call `Attach`, check `IsHooked`, and call the original through `Trampoline` or `TrampolineHandle`. MelonLoader 0.7.3 attaches with Dobby (read on GitHub: `NativeUtils/NativeHooks.cs`, `InternalUtils/BootstrapInterop.cs`, the bootstrap's `Exports.cs`).

## Decision

- `NativeHook<T>` keeps the members the mods use: the `(target, detour)` constructor, which refuses a zero address, `Attach`, `IsHooked`, `Trampoline` and `TrampolineHandle`. A second `Attach` does nothing; the trampolines' delegates are kept alive, as MelonLoader keeps them.
- It attaches through `DobbyHook(target, detour, &trampoline)` of `BepInEx/core/dobby.dll`, the library MelonLoader uses, called by function pointer from the plugin. The `MelonLoader` assembly holds no native or BepInEx code (ADR-006): the core connects the plugin's Dobby to an internal backend.
- MelonLoader passes the detour through `CoreClrDelegateFixer.SanityCheckDetour`, which rewraps a raw pointer to a managed method before attaching; the bridge attaches the detour as given. Both mods give `Marshal.GetFunctionPointerForDelegate` pointers of `[UnmanagedFunctionPointer]` delegates, which that check passes unchanged; a mod giving a raw managed method pointer would need it.
- When Dobby refuses or is missing, the hook stays unhooked, a line says so, and a later `Attach` tries again. MelonLoader marks such a hook hooked, its trampoline the target itself; the bridge lets the mod see `IsHooked` false, which both mods check.

## Rejected alternatives

- BepInEx's `INativeDetour.Create`: it takes a managed delegate, not the native pointer the mods give, so the detour would go native, managed, native, managed; and its provider is a BepInEx setting, not MelonLoader's library.
- MonoMod's native detours: another library than the one the mods were tested with.
