# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

MelonBridge, a BepInEx 6 IL2CPP plugin that runs MelonLoader mods without MelonLoader: it provides the MelonLoader API the mods call, on top of BepInEx, and loads the mods itself (ADR-001). C# on `net6.0` (the runtime BepInEx hosts), built with the .NET 10 SDK or a later one (ADR-012), against `BepInEx.Unity.IL2CPP` 6.0.0-be.788 (ADR-002). First target game: Over the Hill. License: MIT.

Read first, in order: `docs/STATUS.md`, `docs/ROADMAP.md`, `docs/adr/README.md`, `docs/mod-inventory.md`, the plan of the subject in progress (`docs/plans/`). Talk to the user in French; code, comments and docs in English.

## Commands

```sh
uv run tools/check.py                         # check: file sizes, ADR numbers, white space, roadmap, ruff, the tools' pytest, C# build with analyzers, C# tests (before each commit; CI runs it)
uv run tools/check.py --fix-whitespace        # repair what the white space step reports
uv run tools/check.py --update-baseline       # after a file listed in ratchet-baseline.txt shrank
dotnet build MelonBridge.slnx -c Release      # build: src/MelonBridge/bin/Release/net6.0/ holds MelonBridge.dll, MelonBridge.Core.dll, MelonLoader.dll
build.bat                                     # the same build, then the four DLLs the game needs (Tomlet.dll included) gathered in output/, emptied first; a double-click pauses at the end
dotnet test MelonBridge.slnx -c Release --filter Category=Benchmark --logger "console;verbosity=detailed"   # the hot path's benchmark
uv run tools/mod_inventory.py <Mods folder>   # the MelonLoader API the mods reference, from their metadata (docs/mod-inventory.md)
```

Run: copy the four DLLs of `output/` (`build.bat`), or by hand `MelonBridge.dll`, `MelonBridge.Core.dll`, `MelonLoader.dll` and `Tomlet.dll` (from `~/.nuget/packages/samboy063.tomlet/6.2.0/lib/net6.0/`; never the stub `UnityEngine.CoreModule.dll`, never `Mono.Cecil.dll`, which BepInEx has) to `<game>/BepInEx/plugins/MelonBridge/`, put the MelonLoader mods in `<game>/Mods`, turn MelonLoader off (`disable = true` in `<game>/UserData/Loader.cfg`) and launch the game; `<game>/BepInEx/LogOutput.log` shows `MelonBridge 0.1.0 loaded`, then a line per mod file and `N mod(s) loaded`. Over the Hill is `C:\Program Files (x86)\Steam\steamapps\common\over the hill`.

Release: every release carries, besides its zip, a `manifest.json` that the launcher of oth-mods reads at `releases/latest/download/manifest.json`; a release without it breaks the launcher. Write it from the oth-mods repository, on a folder that holds the zip alone: `dotnet run --project tools/ReleaseManifest -c Release -- JordanOlivet/MelonBridge <tag> <folder> none` (its ADR-028). Before publishing, check that the settings panel of OTH.ModSettings still lists the MelonLoader mods.

## Test levels

| Level | Command | Runs in CI |
|-------|---------|------------|
| unit | `dotnet test` in the check: `tests/MelonBridge.Tests` (the core and the API, on Cecil modules built in memory); the tools: `tools/test_*.py`, pytest in the check. | yes, in the check |
| integration | the same `dotnet test`: `ModLoaderTests` and `MelonDispatcherTests` load `tests/MelonBridge.TestMod`, a mod built against the bridge's API, from its bytes. | yes, in the check |
| end-to-end | manual: install the plugin and the mods in Over the Hill, launch, read `BepInEx/LogOutput.log`. | no: needs the game, a window and a GPU |

## Hot paths

The per-frame dispatch of the mods' callbacks (`MelonDispatcher.Update`, `LateUpdate`, `Gui`): it runs every frame for every mod that overrides the callback. Protocol: `DispatchBenchmark` (13 melons, a million frames), the benchmark command above, Release, the same machine, back to back before and after; quote its line `13 melons, 1000000 frames: … ns per frame`. Baseline at R-4: 186.5 ns per frame, 14.3 ns per call.

## Architecture

Three assemblies (ADR-006):

- `src/MelonLoader`: the API the mods call, assembly `MelonLoader` 0.7.3.0. Only what an inventoried mod uses (`docs/mod-inventory.md`). `MelonLogger` writes to an internal sink (ADR-008); `MelonPreferences` reads and writes TOML through Tomlet (ADR-009); `HarmonyInstance` is HarmonyX's, created on first use (ADR-010); `NativeHook` attaches through an internal backend (ADR-011).
- `src/MelonBridge.Core`: the loader, without BepInEx or Unity: `InteropNameRewriter` (ADR-005), `ReferenceChecker`, `ModLoader` (check, load, filter by `MelonGame`, skip duplicates, create; a failing file is skipped), `MelonDispatcher` (callbacks; a failing one is reported through the melon's logger), `InteropDirectoryCatalog` (BepInEx's interop folder), `MelonLogging` (connects the logger's sink, one log source per section), `Preferences` (opens `UserData/MelonPreferences.cfg`, saves it), `HarmonyAutoPatch` (MelonLoader's automatic patching; the plugin gives it HarmonyX's class processor), `MelonFolders` (`MelonEnvironment`), `NativeHookBackend` (connects the plugin's Dobby).
- `src/MelonBridge`: the BepInEx plugin: `Plugin` reads `<game>/Mods` and runs the core; `UnityCallbacks`, a `MonoBehaviour` injected into IL2CPP, forwards Start, Update, LateUpdate, OnGUI and OnApplicationQuit; `SceneCallbacks` patches `SceneManager.Internal_SceneLoaded` and `Internal_SceneUnloaded`; `Dobby` calls `DobbyHook` of BepInEx's Dobby (`BepInEx/core/dobby.dll`, `libdobby.so` on Linux) for `NativeHook`.
- `stubs/UnityEngine.CoreModule`: compile-time signatures of the Unity members the plugin uses, never deployed (ADR-007).
- `tests/MelonBridge.Tests` (net10.0) and `tests/MelonBridge.TestMod`, the fixture mod.
- `build.bat`: the Release build and `output/`; it reads Tomlet's version from `src/MelonLoader/MelonLoader.csproj` and takes the DLL from the NuGet cache.
- `tools/check.py`: the check (ADR-003). `tools/mod_inventory.py`: reads the mods' metadata for `docs/mod-inventory.md`.

## Departures from the global rules

- The first commits went straight to `main`, with the user's agreement: an empty repository had nothing to review against.

## Gotchas

- Restoring `BepInEx.Unity.IL2CPP` needs the Samboy feed besides the BepInEx feed (a Cpp2IL development build); both are in `nuget.config`.
- `net6.0` is out of support: the SDK's warning is turned off (`CheckEolTargetFramework`), or it would fail the build.
- Never commit a game file, an interop assembly or a third-party mod (ADR-002): `.gitignore` refuses every `*.dll`. Never commit decompiled code of a mod (ADR-001).
- MelonLoader and BepInEx name the interop assemblies differently (`Il2CppFMODUnity` against `FMODUnity`, `Il2Cpp.X` against `X`): the loader rewrites each mod's references when it loads it (ADR-005).
- An end-to-end run with mods that load writes the user's `<game>/UserData/MelonPreferences.cfg` at quit, and ModConfigurator creates `UserData/ModConfigurator.cfg`: back `UserData` up before the run and restore it after, unless the user asked to keep the result.
- A Unity member the plugin needs goes into `stubs/UnityEngine.CoreModule` with the exact signature of `BepInEx/interop/UnityEngine.CoreModule.dll` (ADR-007); a mismatch shows only in the game, as a `MissingMethodException`.
- HarmonyX 2.10.2 cannot be constructed on .NET 10, the tests' runtime (a later one when .NET 10 is not installed): nothing a test runs may create a `Harmony`; Harmony's side is checked in the game.
- The tests' registration lists and the logger's sink and events are static (`MelonMod.RegisteredMelons`, `MelonLogger`): the test assembly runs without parallelization, and a test that subscribes to a logger event unsubscribes in a `finally`.
