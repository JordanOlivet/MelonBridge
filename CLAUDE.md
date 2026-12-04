# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

MelonBridge, a BepInEx 6 IL2CPP plugin that runs MelonLoader mods without MelonLoader: it provides the MelonLoader API the mods call, on top of BepInEx, and loads the mods itself (ADR-001). C# on `net6.0` (the runtime BepInEx hosts), built with the .NET 10 SDK, against `BepInEx.Unity.IL2CPP` 6.0.0-be.788 (ADR-002). First target game: Over the Hill. License: MIT.

Read first, in order: `docs/STATUS.md`, `docs/ROADMAP.md`, `docs/adr/README.md`, `docs/mod-inventory.md`, the plan of the subject in progress (`docs/plans/`). Talk to the user in French; code, comments and docs in English.

## Commands

```sh
uv run tools/check.py                         # check: file sizes, ADR numbers, white space, roadmap, ruff, the tools' pytest, C# build with analyzers (before each commit; CI runs it)
uv run tools/check.py --fix-whitespace        # repair what the white space step reports
uv run tools/check.py --update-baseline       # after a file listed in ratchet-baseline.txt shrank
dotnet build MelonBridge.slnx -c Release      # build: src/MelonBridge/bin/Release/net6.0/MelonBridge.dll
uv run tools/mod_inventory.py <Mods folder>   # the MelonLoader API the mods reference, from their metadata (docs/mod-inventory.md)
```

Run: copy `MelonBridge.dll` to `<game>/BepInEx/plugins/` and launch the game; `<game>/BepInEx/LogOutput.log` shows `MelonBridge 0.1.0 loaded`. Over the Hill is `C:\Program Files (x86)\Steam\steamapps\common\over the hill`.

## Test levels

| Level | Command | Runs in CI |
|-------|---------|------------|
| unit | the tools: `tools/test_*.py`, run by pytest in the check. The bridge: absent for now, it has no logic yet; the first logic (R-4) brings an xUnit project, run by `dotnet test` in the check. | the tools: yes, in the check |
| integration | absent for now: it will load test mods built against the bridge's MelonLoader API, outside the game. Comes with R-4. | not yet |
| end-to-end | manual: install the plugin and the mods in Over the Hill, launch, read `BepInEx/LogOutput.log`. | no: needs the game, a window and a GPU |

## Hot paths

The per-frame dispatch of the mods' callbacks (`OnUpdate` and the like), once it exists: it runs every frame for every mod. Protocol to be written with R-4. Until then: none.

## Architecture

- `src/MelonBridge`: the BepInEx plugin (`Plugin`, a `BasePlugin`). For now it only logs its load.
- To come with R-4: a framework-free core (finding mods, reading their attributes, ordering, dispatch), tested alone; the MelonLoader API surface as an assembly named `MelonLoader`; the plugin stays a thin layer over BepInEx.
- `tools/check.py`: the check (ADR-003). `tools/mod_inventory.py`: reads the mods' metadata for `docs/mod-inventory.md`.

## Departures from the global rules

- No unit or integration test of the bridge yet: there is no logic to test; both come with R-4.
- The first commits went straight to `main`, with the user's agreement: an empty repository had nothing to review against.

## Gotchas

- Restoring `BepInEx.Unity.IL2CPP` needs the Samboy feed besides the BepInEx feed (a Cpp2IL development build); both are in `nuget.config`.
- `net6.0` is out of support: the SDK's warning is turned off (`CheckEolTargetFramework`), or it would fail the build.
- Never commit a game file, an interop assembly or a third-party mod (ADR-002): `.gitignore` refuses every `*.dll`. Never commit decompiled code of a mod (ADR-001).
- MelonLoader and BepInEx name the interop assemblies differently (`Il2CppFMODUnity` against `FMODUnity`, `Il2Cpp.X` against `X`): the loader rewrites each mod's references when it loads it (ADR-005).
