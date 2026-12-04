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
- Tests: `MelonPreferencesTests` (18).
- ADR-009; CLAUDE.md.

## Verified

- Tests: `uv run tools/check.py` → `Réussi! - échec : 0, réussite : 61`, `check: 8 steps passed`.
- Each new test seen failing by a planted bug, one at a time: no file value on creation, no validator in the setter, the event raised without a change, a once-subscription kept, priorities ignored, subscribers not isolated, no description comment, `DontSaveDefault` ignored, a broken file overwritten, a wrong-typed value not caught, `SetFilePath` not loading, `LoadFromFile` not refreshing, `CreateCategory` not finding the existing one, a duplicate entry allowed, `ResetToDefault` doing nothing, a dotted category's failure not caught.
- In the game (BepInEx alone, MelonLoader off, the user's `UserData` backed up), `BepInEx/LogOutput.log`:
  - `Preferences read from …\UserData\MelonPreferences.cfg`, then `5 mod(s) loaded`: Elevation, ModConfigurator, OTHImprovedEngineSounds, QuickShift, UpgradeRefund.
  - `[Info   : Elevation] Elevation loaded`; `[Info   :ModConfigurator] MelonPreferences Loaded from UserData/ModConfigurator.cfg`; `[Info   :ModConfigurator] ModConfigurator 0.9.0 loaded - Settings > Mods, mod bindings in Settings > Controls`; `[Info   :QuickShift] Loaded. ShiftTime=0,05s, NeutralGear=True`; `[Info   :Improved_Engine_Sounds] Engine event found (23 car types).` (through the renamed FMOD interop).
  - At quit, `UserData/MelonPreferences.cfg` kept its `[OverTheHillUnlimited]` section byte for byte and gained `[ImprovedEngineSounds]`, `[Elevation]` (with its comments) and `[QuickShift]`; `UserData/ModConfigurator.cfg` was created.
  - A second run after the `SceneManager` fix: no `GetTypesFromAssembly` warning, both scene hooks, the same five mods.
- A third run after the review's fixes: `Preferences read from …`, `5 mod(s) loaded`, `MelonPreferences Loaded from C:\…\UserData\ModConfigurator.cfg` (the relative path now made absolute); at quit `MelonPreferences.cfg` written whole (2527 bytes, four sections) and no `.tmp` left.
- After each run the user's `UserData` was restored: `MelonPreferences.cfg` checked against its SHA-256 from before, `ModConfigurator.cfg` removed, `Loader.cfg` unchanged; the plugin removed from the game.

## Review

The review before the pull request (deep: the user's settings file) found no path that writes wrong data, and checked binary compatibility and MelonLoader's behavior against the real `MelonLoader.dll`. Fixed, with tests first (seen failing on the code before the fix, or by a planted bug):

- One failure stopped the whole save: a null value made Tomlet throw and no file was written; a file that could not be written (read-only) stopped the others and reached the mod through `SaveToFile`. Now a null value is left out (as in MelonLoader), each entry and each file is written on its own, and a file that cannot be written is reported and not tried again.
- `File.WriteAllText` truncates then writes: a game killed during the quit save could leave a file that reads back without its last sections. The file is now written to a temporary file and swapped in.
- A file no category used any more was still written at quit; a category's own relative path depended on the current folder at quit; one handler subscribed twice ran twice; an old identifier's key stayed beside the new one; "Preferences read from" and "MelonPreferences Saved to" were logged when the read or the write had failed. All fixed.
- Two first plants left their tests green: the test of `SetFilePath` to the default file did not show two documents for one path, and the read-only test called `SaveToFile(false)`, which prints nothing. Both tests were tightened, then seen failing.
- Not seen failing: the per-entry guard for a value Tomlet cannot write: the one type found that Tomlet rejects (`IntPtr`) overflows the stack and ends the process, under MelonLoader as well; no mod uses it. The temporary-file swap has no unit test; the game run shows the file written whole and no temporary file left.
- The reviewer decompiled the mods and MelonLoader's preference types into the scratchpad to compare behavior; those files were deleted, nothing reached the repository (ADR-001).

## Not verified

- The mods' features in play (QuickShift's shifting, ImprovedEngineSounds' sound, ModConfigurator's settings screen, which also needs R-7's automatic patching): the runs stop at the main menu.
