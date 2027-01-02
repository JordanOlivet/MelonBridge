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

In the game, on 2027-01-02, by the oth-mods session, with `main` at `be259cf` and BepInEx be.794 (the plugin is compiled against be.788):

- Steam Deck, SteamOS, the game's native Linux version, Dynamic Weather 0.15.1 as the only MelonLoader mod (its `BepInEx/LogOutput.log` read here): `Native hooks through …/BepInEx/core/libdobby.so`, `1 mod(s) loaded`, then `[Dynamic_Weather] Weather network: hook installed (shared with other mods)`, no error line. The game stayed up more than 40 s after the hook and quit on command.
- Windows, the user's game folder (as reported, log not read here): `7 mod(s) loaded`, the same hook line, that session's play script passed.

## Not verified

- Driving on the Deck: the script stayed in the lobby state, its capture was black; the evidence is the log alone.
- What the hook does in multiplayer on Linux, and GunthersPlus's hook there.
- Steam's crash handler uploaded one "assert" dump as the Deck's game quit: its cause was not looked for, nor whether it happens without MelonBridge.
