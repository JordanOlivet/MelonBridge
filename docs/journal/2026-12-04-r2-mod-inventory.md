# 2026-12-04 — R-2: inventory of the MelonLoader mods

No plan: a read-only inventory, with no contract or code of the bridge touched.

## Found

- Over the Hill's `Mods` folder holds 13 MelonLoader mods, OverTheHillUnlimited disabled (`.dll_disabled`) by the user. All built against MelonLoader 0.7.3.0, Il2CppInterop 1.5.1.0, 0Harmony 2.10.2.0. None references another mod, none is a `MelonPlugin`. The result is `docs/mod-inventory.md`.
- The bootstrap's byte grep listed `MelonEvents` for OverTheHillUnlimited: its metadata references no `MelonEvents`, only `MelonEvent<T, T>` through `MelonPreferences_Entry<T>.OnEntryValueChanged`. R-7's `MelonEvents` is in fact a preferences need.
- API the roadmap does not hold yet: `NativeHook<T>` (DynamicWeather, GunthersPlus); MelonLoader's automatic Harmony patching, which four mods depend on (checked in MelonLoader 0.7.3's `MelonBase.HarmonyInit`, read on GitHub); `MelonLogger`'s callback handlers and `RegisteredMelons`, used by the four Johnathan mods.
- Interop, for R-3: every one of the 1018 game type references resolves in BepInEx's interop, by the same name (563) or once the `Il2Cpp` prefix is taken off the assembly and the namespace (455). Il2CppInterop: mods reference 1.5.1.0, BepInEx ships 1.5.3.0; 0Harmony 2.10.2.0 on both sides.
- MelonLoader's `UserData/MelonPreferences.cfg` already holds the user's settings (OverTheHillUnlimited's section).

## Done

- `tools/mod_inventory.py`: reads a mod's metadata tables with dnfile (assembly references, assembly attributes, member references with their decoded signature, the callbacks its `MelonMod` subclass defines) and prints the union over all mods. No decompiling (ADR-001).
- `docs/mod-inventory.md`: the mods, the API per roadmap subject with signatures and counts, the interop names.

## Verified

- The tool run over the 13 mods: every mod read, no signature warning. Its output after a refactoring of its blob reading was identical to the one before (`diff`: no difference).
- The callback list was read from the installed `MelonLoader.dll`'s virtual methods of `MelonBase`, `MelonMod`, `MelonPlugin`.
- The type name comparison was a one-off script, not kept: each mod `TypeRef` looked up among the `TypeDef`s of `BepInEx/interop/<assembly>.dll`, then with the `Il2Cpp` prefix taken off.

## Not verified

- No unit test for the tool: it is a development aid, checked by its run over the real mods; a fixture would be a mod DLL, which the repository refuses (ADR-002).
- Member references against BepInEx's interop were not compared: R-3.
