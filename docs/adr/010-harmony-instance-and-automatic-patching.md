# ADR-010 — One Harmony instance per melon, and MelonLoader's automatic patching

**Date**: 2026-12-04 · **Status**: accepted

Seven of the inventoried mods patch the game with Harmony (R-2). Two take `MelonBase.HarmonyInstance` and patch by hand; four declare `[HarmonyPatch]` classes and rely on MelonLoader to apply them; one opts out with `[HarmonyDontPatchAll]` and patches itself. BepInEx ships HarmonyX 2.10.2, the version the mods reference.

## Decision

- `MelonBase.HarmonyInstance` is a HarmonyX instance with MelonLoader 0.7.3's id, `"{assembly full name}:{Info.Name}"`, created on first use, once even from two threads. MelonLoader creates it at registration; on first use is the same for the mods and lets the bridge's tests run where HarmonyX cannot be constructed (.NET 10, the tests' runtime, crashes in HarmonyX 2.10.2's constructor).
- Automatic patching follows MelonLoader 0.7.3's `MelonBase.HarmonyInit` (read on GitHub): after the mods are created and before any `OnInitializeMelon`, every loadable type of a mod's assembly goes through `HarmonyInstance.CreateClassProcessor(type, false).Patch()`, unless the assembly carries `[HarmonyDontPatchAll]`. A type that fails is logged through the melon's logger and the next one goes on; types that do not load are skipped with a warning. One line per melon gives the number of methods patched, or says it was not patched for `[HarmonyDontPatchAll]`.
- The core decides which types go and isolates their failures; the plugin gives it HarmonyX's class processor. The core's tests use a recorder; the game run proves HarmonyX's side.
- `MelonEnvironment.UserDataDirectory` is `<game>/UserData`, as under MelonLoader's default configuration; the preferences file is in it.
- The plugin does not unpatch at quit: the process ends. MelonLoader unpatches each melon when it unregisters it.

## Correction to ADR-006

ADR-006 says MelonLoader 0.7.3's code was not seen calling `OnDeinitializeMelon` at quit. It does: `MelonAssembly` subscribes to `OnApplicationDefiniteQuit` and unregisters its melons, which runs `OnDeinitializeMelon`. The bridge's behavior, calling it at `OnApplicationQuit`, is unchanged.

## Rejected alternatives

- Calling `Harmony.PatchAll(assembly)`: MelonLoader patches type by type so one failing class does not stop the others; `PatchAll` stops at the first failure.
- Running the tests on .NET 6 for HarmonyX: CI has the .NET 10 SDK only, and the patching decisions are the bridge's logic, HarmonyX's patching is not.
