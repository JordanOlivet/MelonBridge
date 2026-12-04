# 2026-12-04 — R-2: inventory of the MelonLoader mods

No plan: a read-only inventory, with no contract or code of the bridge touched.

## Found

- Over the Hill's `Mods` folder holds 13 MelonLoader mods, OverTheHillUnlimited disabled (`.dll_disabled`) by the user. All built against MelonLoader 0.7.3.0; the 12 that reference Il2CppInterop reference 1.5.1.0, the 7 that reference 0Harmony 2.10.2.0. None references another mod, none is a `MelonPlugin`. The result is `docs/mod-inventory.md`.
- The bootstrap's byte grep listed `MelonEvents` for OverTheHillUnlimited: its metadata references no `MelonEvents`, only `MelonEvent<T, T>` through `MelonPreferences_Entry<T>.OnEntryValueChanged`. R-7's `MelonEvents` is in fact a preferences need (R-6), and R-7's `ClassInjector` comes with BepInEx's Il2CppInterop. Both roadmap changes are proposed to the user at the close, with the subjects below.
- API the roadmap does not hold yet: `NativeHook<T>` (DynamicWeather, GunthersPlus); MelonLoader's automatic Harmony patching, which four mods depend on (checked in MelonLoader 0.7.3's `MelonBase.HarmonyInit`, read on GitHub); `MelonLogger`'s callback handlers and `RegisteredMelons`, used by the four Johnathan mods.
- Interop, for R-3: every one of the 1018 game type references resolves in BepInEx's interop, by the same name (563) or once the `Il2Cpp` prefix is taken off the assembly and the namespace (455). Il2CppInterop: mods reference 1.5.1.0, BepInEx ships 1.5.3.0; 0Harmony 2.10.2.0 on both sides.
- MelonLoader's `UserData/MelonPreferences.cfg` already holds the user's settings (OverTheHillUnlimited's section).

## Done

- `tools/mod_inventory.py`: reads a mod's metadata tables with dnfile (assembly references, assembly attributes decoded by their constructor's signature, member references with their decoded signature, the callbacks its `MelonMod` subclass defines) and prints the union over all mods. A folder yields its `*.dll` and `*.dll_disabled`. A file it cannot read fails the run (exit 1); a signature it cannot decode is a warning, never a guess. No decompiling (ADR-001).
- `tools/test_mod_inventory.py`: unit tests of the decoding on hand-built blobs, run by the check (`pytest`). The check gains a seventh step, "Python tests". ADR-004 records dnfile and pytest.
- `docs/mod-inventory.md`: the mods, the API per roadmap subject with signatures and counts, the interop names.

## Verified

- The tool run over the 13 mods with the documented command (the folder alone): 13 mods read, exit 0, no warning. After the review's fixes, member names and counts are the same as before them; only the type names gained their namespace.
- The callback list was read from the installed `MelonLoader.dll`'s virtual methods of `MelonBase`, `MelonMod`, `MelonPlugin`.
- The type name comparison was a one-off script, not kept: each mod `TypeRef` looked up among the `TypeDef`s of `BepInEx/interop/<assembly>.dll`, then with the `Il2Cpp` prefix taken off.

## Review

The review before the pull request found six defects, none of which changed the numbers of the inventory. Each was fixed with a unit test first, seen failing on the code before the fix (11 of the 12 tests; the twelfth, `compressed_uint`, was seen failing by a planted bug, then removed):

- The documented command left out the disabled mod: a folder now yields `*.dll_disabled` too.
- A file that is not a module crashed the run, and a missing one exited 0: both are now an error on stderr and exit 1. `UnityPlayer.dll`, `README.txt` and a missing path checked by hand: three errors, exit 1.
- An element type the reader does not decode (`ARRAY`, `FNPTR`) was printed and the reader lost its place: it now raises, and the signature is a warning.
- An empty string ended the reading of attribute arguments: they are now read by the constructor's parameter types.
- Type names lost their namespace, so `System.Action` and `Il2CppSystem.Action` printed the same: names are now full.
- Document claims: Il2CppInterop is referenced by 12 mods, not 13, and 0Harmony by 7; the `MelonEventBase<LemonAction<T1, T2>>` base was read from MelonLoader's metadata.

Left as they are: callbacks are found on direct subclasses of `MelonMod` only (no mod has an intermediate base class); the folder glob is case-sensitive on Linux (the tool runs on the Windows game folder).

## Not verified

- Member references against BepInEx's interop were not compared: R-3.
