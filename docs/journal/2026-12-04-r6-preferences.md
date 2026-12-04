# 2026-12-04 — R-6: MelonPreferences

## Plan

- Goal: the mods' preferences (`MelonPreferences`, categories, typed entries, validators, `OnEntryValueChanged`, a category's own file) work as under MelonLoader 0.7.3, in MelonLoader's files.
- Approach: the API in the `MelonLoader` assembly, TOML through Tomlet 6.2.0 with MelonLoader's calls, the file opened by the core before the mods load and saved when the game quits (ADR-009).
- Test level: unit (values, validators, events, files) on temporary folders; end-to-end in the game, with the user's `UserData` backed up before and restored after.
- Risks: the user's settings file. No plan was validated by the user for this subject: the user let the agent go on overnight; the API has no latitude, the choices (MelonLoader's files, Tomlet) are ADR-009's.

## Found

- MelonLoader 0.7.3, read on GitHub: the file is read at startup and written at quit; a category's name goes to Tomlet as it is and an entry's key is quoted; `SetFilePath(path)` is `SetFilePath(path, autoload: true, printmsg: true)`; a file that fails to parse is flagged and never written; `CreateEntry` throws on a duplicate and on an invalid default; the value setter validates, then raises `OnEntryValueChanged(old, new)` only on a change; the static `CreateEntry` looks its category up by the entry's identifier (a slip).
- Tomlet splits a category name with a dot into nested tables when it writes but not when it reads, so such a category's entries cannot be placed: MelonLoader catches the exception and drops them. No real mod names a category with a dot (their names, read from their call sites: Elevation, ModConfigurator, BetterShadows, OTHMenu, DynamicWeather, FastTravel, GunthersPlus, WetWorld, OTHCarStats, ImprovedEngineSounds, PerfFix, PerfFixVisual, OverTheHillUnlimited, QuickShift).
- Offline, with the loader's rewrite and check on the 13 mods: after R-6, five mods miss no MelonLoader member (Elevation, ModConfigurator, OTHImprovedEngineSounds, QuickShift, UpgradeRefund); the others miss `MelonEnvironment.UserDataDirectory`, `MelonBase.HarmonyInstance`, `HarmonyDontPatchAll` (R-7) and `NativeHook<T>` (R-9).
- `AccessTools.TypeByName`, used to find `SceneManager`, scans every assembly and made HarmonyX log a `ReflectionTypeLoadException` warning for `UnityEngine.CoreModule`: replaced by `Type.GetType` with the assembly-qualified name.
- NuGet packages are not copied to a library's output: `Tomlet.dll` is deployed from the NuGet cache, as `Mono.Cecil.dll` is not deployed at all (BepInEx has it).

## Done

- `src/MelonLoader`: `MelonPreferences`, `MelonPreferences_Category`, `MelonPreferences_Entry` and `<T>`, `MelonEventBase<T>`, `MelonEvent<T1, T2>`, `LemonAction<T1, T2>`, `Preferences/ValueValidator`, `IValueRange`, `ValueRange<T>`, `Preferences/PreferencesFile`; `MelonLogger.ReportFailure` for the bridge's own failures.
- `src/MelonBridge.Core`: `Preferences.Open` and `Save`.
- `src/MelonBridge`: opens `<game>/UserData/MelonPreferences.cfg` before loading the mods, saves at quit after the mods' `OnDeinitializeMelon`; finds `SceneManager` by its assembly-qualified name.
- Tests: `MelonPreferencesTests` (10).
- ADR-009; CLAUDE.md.

## Verified

- Tests: `uv run tools/check.py` → `Réussi! - échec : 0, réussite : 53`, `check: 8 steps passed`.
- Each new test seen failing by a planted bug, one at a time: no file value on creation, no validator in the setter, the event raised without a change, a once-subscription kept, priorities ignored, subscribers not isolated, no description comment, `DontSaveDefault` ignored, a broken file overwritten, a wrong-typed value not caught, `SetFilePath` not loading, `LoadFromFile` not refreshing, `CreateCategory` not finding the existing one, a duplicate entry allowed, `ResetToDefault` doing nothing, a dotted category's failure not caught.
- In the game (BepInEx alone, MelonLoader off, the user's `UserData` backed up), `BepInEx/LogOutput.log`:
  - `Preferences read from …\UserData\MelonPreferences.cfg`, then `5 mod(s) loaded`: Elevation, ModConfigurator, OTHImprovedEngineSounds, QuickShift, UpgradeRefund.
  - `[Info   : Elevation] Elevation loaded`; `[Info   :ModConfigurator] MelonPreferences Loaded from UserData/ModConfigurator.cfg`; `[Info   :ModConfigurator] ModConfigurator 0.9.0 loaded - Settings > Mods, mod bindings in Settings > Controls`; `[Info   :QuickShift] Loaded. ShiftTime=0,05s, NeutralGear=True`; `[Info   :Improved_Engine_Sounds] Engine event found (23 car types).` (through the renamed FMOD interop).
  - At quit, `UserData/MelonPreferences.cfg` kept its `[OverTheHillUnlimited]` section byte for byte and gained `[ImprovedEngineSounds]`, `[Elevation]` (with its comments) and `[QuickShift]`; `UserData/ModConfigurator.cfg` was created.
  - A second run after the `SceneManager` fix: no `GetTypesFromAssembly` warning, both scene hooks, the same five mods.
- After each run the user's `UserData` was restored: `MelonPreferences.cfg` checked against its SHA-256 from before, `ModConfigurator.cfg` removed, `Loader.cfg` unchanged; the plugin removed from the game.

## Not verified

- The mods' features in play (QuickShift's shifting, ImprovedEngineSounds' sound, ModConfigurator's settings screen, which also needs R-7's automatic patching): the runs stop at the main menu.
