# Roadmap

The one ordered list of the planned work; the rule is in the common process rules, "Roadmap". States: `[ ]` todo, `[~]` in progress, `[x]` done and verified, `[-]` dropped (with the reason).

## Not scheduled

- [ ] R-12 OverTheHillUnlimited runs in Over the Hill, at its next update (disabled by the user: it crashed the game in some cases)

## Dropped

## Released

## v0.1.1 (2027-01-02, tag v0.1.1)

- [x] R-13 The mods' native hooks on the game's native Linux version: BepInEx ships `libdobby.so` there, where `dobby.dll` was loaded by name. Proven in the game on a Steam Deck (journal `2027-01-01-r13-linux-native-hooks.md`)
- [x] R-14 The build and the check run with any installed .NET SDK that can build the project, not only the .NET 10 one `global.json` asks for
- [x] R-15 The plugin no longer fails on a Dobby of another architecture: only the native hooks are refused (PR #11). With BepInEx's default settings BepInEx stops first, on the same library (journal `2027-01-02-v0.1.1.md`)

## v0.1.0 (2026-12-04, tag v0.1.0)

- [x] R-1 Repository bootstrap: docs, check, CI, plugin skeleton
- [x] R-2 Inventory of the wanted MelonLoader mods and the MelonLoader API each one calls
- [x] R-3 Spike: run a mod built against MelonLoader's interop (`Il2Cpp` prefixes) on BepInEx's interop, and decide how (ADR)
- [x] R-4 Loader: find the mods in a folder, read `MelonInfo` and `MelonGame`, create them, run their lifecycle callbacks; the interop name rewriter (ADR-005); `MelonBase.Info`, `RegisteredMelons`
  - [x] R-4.1 xUnit test project, `dotnet test` in the check
  - [x] R-4.2 Interop name rewriter in `MelonBridge.Core`
  - [x] R-4.3 `MelonLoader` assembly: base types, attributes, lifecycle callbacks
  - [x] R-4.4 Loader: find, rewrite, check, load, filter, create, dispatch
  - [x] R-4.5 Plugin: Unity and scene callbacks, quit; a test mod in the game
- [x] R-5 `MelonLogger` and `LoggerInstance` on BepInEx's log, with the logger's callback handlers
- [x] R-6 `MelonPreferences`, with `OnEntryValueChanged` (`MelonEvent`)
- [x] R-7 Harmony instance and automatic patching of each mod (`HarmonyDontPatchAll`), `MelonEnvironment`
- [x] R-9 `NativeHook<T>` on BepInEx's native detours
- [x] R-10 `build.bat`: the Release build and the four DLLs the game needs in `output/` (PR #8)
- [x] R-11 A log line for each preferences file saved (PR #9)
- [x] R-8 The 12 enabled mods of `docs/mod-inventory.md` run in Over the Hill (journal `2026-12-04-r8-play.md`)
