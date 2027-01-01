# 2027-01-01 — R-13: native hooks on Linux

## Found

- BepInEx be.788's packages (`BepInEx-Unity.IL2CPP-linux-x64` and `-win-x64`, build `5b766a3`): the same Dobby is `BepInEx/core/libdobby.so` on Linux and `BepInEx/core/dobby.dll` on Windows. `libdobby.so` exports `DobbyHook` under its plain name; it needs only libstdc++, libgcc and libc.
- BepInEx's own binding (`Hook/Dobby/DobbyLib.cs`) declares the same signature on both platforms, so only the file name differed.
- Steam lists Over the Hill for Windows and Linux.

## Verified

A console harness, not kept in the repository, compiles `src/MelonBridge/Dobby.cs` as it is and hooks the C library's `abs` through `NativeHook<T>` with a detour that calls the trampoline and adds 1000. Linux run: Ubuntu under WSL, .NET 6 runtime, be.788's `libdobby.so`.

- Before the change, on Linux: Dobby is not loaded and the hook is refused.
- After the change, on Linux: `abs(-5)` gives 1005, `IsHooked` is true.
- After the change, on Windows, with be.788's `dobby.dll`: the same result.

No automated test: the tests never load BepInEx, and Dobby is not in the repository (ADR-002).

## Not verified

- The mods' native hooks in the game on Linux: the game was not run there. The targets come from the mods, which were written against the Windows version.
