# 2026-12-04 — R-9: NativeHook

## Plan

- Goal: MelonLoader's `NativeHook<T>`, used by DynamicWeather and GunthersPlus, attaches native detours under BepInEx.
- Approach: the members the mods use in the `MelonLoader` assembly; the attach through Dobby, MelonLoader's library, from the copy in `BepInEx/core`, called by the plugin; the core connects them (ADR-011).
- Test level: unit (attach once, a callable trampoline, a refused attach, zero addresses) with a fake backend; end-to-end (the two mods in the game).
- No plan was validated by the user for this subject: the user let the agent go on overnight; the one choice, Dobby over BepInEx's `INativeDetour`, is ADR-011's.

## Found

- MelonLoader 0.7.3 (read on GitHub): `NativeHook<T> where T : Delegate`; `Attach` passes the target by pointer to the bootstrap's `NativeHookAttach`, which calls `Dobby.HookAttach` and writes the trampoline back; the trampoline delegate is `Marshal.GetDelegateForFunctionPointer`; when its detour sanity check fails it returns early and the hook is still marked hooked, its trampoline the target.
- BepInEx be.788 ships `BepInEx/core/dobby.dll`, exporting `DobbyHook`, `DobbyDestroy`, `DobbyPrepare` and others; its `INativeDetour.Create<T>(IntPtr, T)` takes a managed delegate.
- The mods reference only the `(IntPtr, IntPtr)` constructor, `Attach`, `IsHooked`, `Trampoline` and `TrampolineHandle` (R-2).
- In the game, `OTH Mod Manager` (the user's own BepInEx plugin) logged `the game was stuck for 7,8 s` at the game's first frame, "inside a hook of ours: core" by its own debug log; the same warning came in the R-7 run (ten mods), not in the R-6 run (five). Not followed up: it is no crash and points at that plugin's hook; noted for the user.

## Done

- `src/MelonLoader/NativeUtils/NativeHook.cs`: `NativeHook<T>`, the internal backend interface.
- `src/MelonBridge.Core/NativeHookBackend.cs`: connects a backend.
- `src/MelonBridge/Dobby.cs`: loads `BepInEx/core/dobby.dll`, calls `DobbyHook` by function pointer; the plugin connects it before the mods load (unsafe code allowed in the plugin).
- Tests: `NativeHookTests` (4).
- ADR-011; CLAUDE.md.

## Verified

- Tests: `uv run tools/check.py` → `Réussi! - échec : 0, réussite : 72`, `check: 8 steps passed`.
- Each new test seen failing by a planted bug, one at a time: a second `Attach` hooking again, a refused attach marked hooked, a zero target accepted, target and detour swapped.
- Offline, the loader's check on the 13 mods: none misses a MelonLoader member.
- In the game (BepInEx alone, MelonLoader off, the user's `UserData` backed up), `BepInEx/LogOutput.log`:
  - `Native hooks through …\BepInEx\core\dobby.dll`
  - `12 mod(s) loaded`, the twelve enabled mods, DynamicWeather and GunthersPlus included.
  - `Gunther's Performance Plus: Harmony patched 34 method(s)`, then `[Info   :Gunther's_Performance_Plus] Installed shared Fusion reliable dispatcher hook (F1Z.OTH.ReliableHub.2).` (its native hook, through `NativeHook`), then its shop lines (`Engine: highest original Engine_stage_3 …`).
  - No error from a mod; the game ran to the main menu and quit cleanly.
- The user's `UserData` restored after the run (`MelonPreferences.cfg` against its SHA-256, `ModConfigurator.cfg` removed, `Loader.cfg` unchanged); the plugin removed.

## Review

The review before the pull request found no defect; the signatures and Dobby's return convention (`RS_SUCCESS` = 0) were checked. Fixed: the comment on the kept trampolines; ADR-011 now states the step of MelonLoader the bridge skips (`SanityCheckDetour`) and why neither mod needs it; Dobby's two failures (not loaded, no export) have their own messages with the load error, and `Load` returns nothing nobody read; the inventory's stale "not in the roadmap"; a test that a refused attach is tried again (seen failing by keeping the refused hook from retrying). Left: the trampolines' keep-alive list has no test (a garbage collector test would prove little); the game run shows GunthersPlus's hook working.

## Not verified

- DynamicWeather's native hook: the mod logged nothing to the main menu; it may attach in a session.
- The hooks' effect in play (multiplayer messages for both mods).
