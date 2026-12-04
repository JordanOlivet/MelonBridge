# MelonLoader mod inventory

The MelonLoader mods the bridge must run, and the MelonLoader API each one calls (ADR-001: the API grows one mod at a time). Read from the mods' metadata with `uv run tools/mod_inventory.py <Mods folder>`, without decompiling. State of 2026-12-04, Over the Hill's `Mods` folder.

Rerun the tool when a mod is added or updated, and update this file.

## The mods

All 13 are built against MelonLoader 0.7.3.0. The 12 that reference Il2CppInterop (all but OTHImprovedEngineSounds) reference 1.5.1.0; the 7 that reference 0Harmony reference 2.10.2.0. None references another mod.

| Mod (file) | Name, version, author | `MelonGame` | Callbacks it overrides | Notes |
|------------|-----------------------|-------------|------------------------|-------|
| Elevation | Elevation 0.1.0, letulip | any game | `OnInitializeMelon`, `OnUpdate` | |
| ModConfigurator | ModConfigurator 0.9.0, Probastian | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate` | In-game settings screen for every mod: walks `MelonPreferences.Categories` and their entries. Relies on automatic Harmony patching. |
| OTH.BetterShadows | Better Shadows 0.10.2, Johnathan | Funselektor, over the hill | `OnInitializeMelon`, `OnLateUpdate`, `OnSceneWasLoaded` | Johnathan suite (see below). |
| OTH.DynamicWeather | Dynamic Weather 0.15.1, Johnathan | Funselektor, over the hill | `OnInitializeMelon`, `OnLateInitializeMelon`, `OnUpdate` | Johnathan suite; `NativeHook<T>`. |
| OTH.FastTravel | Fast Travel 0.10.0, Johnathan | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate` | Johnathan suite. |
| OTH.GunthersPlus | Gunther's Performance Plus 0.11.8-mp-beta1 | any developer, over the hill | `OnInitializeMelon`, `OnLateInitializeMelon`, `OnUpdate`, `OnLateUpdate`, `OnGUI`, `OnDeinitializeMelon` | `NativeHook<T>`; relies on automatic Harmony patching. |
| OTH.WetWorld | Wet World 0.31.2, Johnathan | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate`, `OnLateUpdate`, `OnSceneWasUnloaded`, `OnDeinitializeMelon` | Johnathan suite. |
| OTHCarStats | OTHCarStats 1.0.1, KoZi | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate`, `OnLateUpdate` | Patches by hand through `HarmonyInstance`. |
| OTHImprovedEngineSounds | Improved Engine Sounds 0.1.0, Hansenbansen | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate`, `OnDeinitializeMelon` | |
| OTHPerfFix | Performance Fixes 0.3.1, Hansenbansen | Funselektor, over the hill | `OnInitializeMelon`, `OnUpdate`, `OnSceneWasUnloaded` | Patches by hand through `HarmonyInstance`; `OnEntryValueChanged`. |
| QuickShift | QuickShift 0.1.0, Spencer | Funselektor, over the hill | `OnInitializeMelon` | Relies on automatic Harmony patching. |
| UpgradeRefund | Upgrade Refund 0.1.1 | any game | `OnInitializeMelon`, `OnUpdate` | Relies on automatic Harmony patching. |
| OverTheHillUnlimited.MelonLoader (disabled: `.dll_disabled`; still wanted, the user turned it off because it crashed the game in some cases under MelonLoader, and will test it again at its next update) | Over the Hill Unlimited 0.4.5, t04glovern | Funselektor, over the hill | `OnInitializeMelon`, `OnLateInitializeMelon`, `OnUpdate`, `OnDeinitializeMelon` | `[HarmonyDontPatchAll]`, own `Harmony` and `PatchAll`; `ClassInjector`; `OnEntryValueChanged`. |

The Johnathan suite (BetterShadows, DynamicWeather, FastTravel, WetWorld) shares one pattern: its own `MelonLogger.Instance`, the logger's callback handlers (it sees every mod's log lines), `MelonTypeBase<MelonMod>.RegisteredMelons` with each melon's `Info` (it lists the loaded mods), and `MelonPreferences.GetCategory` across categories.

## The MelonLoader API to provide

Members with their signature, and how many of the 13 mods call them. A missing member makes the mod fail to load (ADR-001), so each overload counts.

### Base types, attributes, lifecycle (R-4)

- `MelonMod()`, subclassed by all 13; `MelonBase.Info` (4) -> `MelonInfoAttribute`; `MelonTypeBase<MelonMod>.RegisteredMelons` (4): `static ReadOnlyCollection<MelonMod>`.
- `MelonInfoAttribute(Type, string name, string version, string author, string downloadLink)` (13) and its getters `Name`, `Version`, `Author` (4). `MelonGameAttribute(string developer, string game)` (13): both null means any game.
- Callbacks overridden: `OnInitializeMelon` (13), `OnUpdate` (11), `OnLateUpdate` (4), `OnDeinitializeMelon` (4), `OnLateInitializeMelon` (3), `OnSceneWasUnloaded` (2), `OnSceneWasLoaded` (1), `OnGUI` (1). No mod overrides `OnFixedUpdate`, `OnApplicationQuit`, `OnSceneWasInitialized` or the `MelonPlugin` callbacks; no mod is a `MelonPlugin`.

### Logging (R-5)

- `MelonBase.LoggerInstance` (12) -> `MelonLogger.Instance`; `new MelonLogger.Instance(string)` (5).
- `MelonLogger.Instance.Msg(string)` (12), `Warning(string)` (10), `Error(string)` (3).
- Static `MelonLogger.Msg(string)` (7), `Warning(string)` (3), `Error(string)` (1).
- Events of `MelonLogger`: `ErrorCallbackHandler` (5, one removes it), `WarningCallbackHandler` (4), both `Action<string, string>`; `MsgDrawingCallbackHandler` (4), `Action<ColorARGB, ColorARGB, string, string>`, so `MelonLoader.Logging.ColorARGB` too.

### Preferences (R-6)

- `MelonPreferences`: `CreateCategory(string)` (5), `CreateCategory(string, string)` (9), `GetCategory(string)` (5), `CreateEntry<T>(string, string, T, string, string, bool, bool, ValueValidator)` (3), `Save()` (1), the field `Categories`: `List<MelonPreferences_Category>` (1).
- `MelonPreferences_Category`: `CreateEntry<T>(string, T, string, string, bool, bool, ValueValidator, string)` (12), `GetEntry<T>(string)` (6), `SaveToFile(bool)` (9), `LoadFromFile(bool)` (1), `SetFilePath(string)` (1), the field `Entries`: `List<MelonPreferences_Entry>` (1), `Identifier`, `DisplayName`, `IsHidden` (1).
- `MelonPreferences_Entry<T>`: `Value` get (12) and set (9), `DefaultValue` (4), the field `OnEntryValueChanged`: `MelonEvent<T, T>` (2), with `MelonEventBase<T>.Subscribe(T, int, bool)` and `LemonAction<T1, T2>(object, IntPtr)`. In MelonLoader 0.7.3's metadata, `MelonEvent<T1, T2>` derives from `MelonEventBase<LemonAction<T1, T2>>`.
- `MelonPreferences_Entry` (ModConfigurator): `Identifier`, `DisplayName`, `Description`, `IsHidden`, `Category`, `BoxedValue` get and set, `Validator`, `GetReflectedType()`, `GetDefaultValueAsString()`, `ResetToDefault()`.
- `MelonLoader.Preferences.ValueValidator` (in the `CreateEntry` signatures, 12), `IValueRange.MinValue` and `MaxValue` (1), `ValueRange<T>(T, T)` (1).
- The file stays MelonLoader's `UserData/MelonPreferences.cfg` (TOML), which already holds the user's settings.

### Harmony, environment, native hooks (R-7)

- `MelonBase.HarmonyInstance` (2) -> `HarmonyLib.Harmony`.
- `HarmonyInstance` is created at registration with the id `"{assembly full name}:{Info.Name}"`. Automatic patching: MelonLoader 0.7.3's `MelonBase.HarmonyInit` patches every class of the mod's assembly, as `Harmony.PatchAll(Assembly)` does, unless the assembly carries `[HarmonyDontPatchAll]` (1). ModConfigurator, GunthersPlus, QuickShift and UpgradeRefund declare `[HarmonyPatch]` classes and never call `PatchAll`: they depend on it.
- `MelonLoader.Utils.MelonEnvironment.UserDataDirectory` (7): `static string`.
- `MelonLoader.NativeUtils.NativeHook<T>` (2: DynamicWeather, GunthersPlus): `NativeHook(IntPtr target, IntPtr detour)`, `Attach()`, `IsHooked`, `Trampoline` (1), `TrampolineHandle`. Not in the roadmap yet.

### Provided by BepInEx already

- `0Harmony`: the mods reference 2.10.2.0, BepInEx be.788 ships 2.10.2.0. Used: `Harmony(string)`, `Patch`, `PatchAll(Type)`, `UnpatchSelf`, `HarmonyMethod`, `AccessTools.Method`, the `HarmonyPatch`, `HarmonyPrefix`, `HarmonyPostfix`, `HarmonyPriority` attributes, `MethodType`.
- `Il2CppInterop.Runtime` and `.Common`: the mods reference 1.5.1.0, BepInEx ships 1.5.3.0. Used: arrays (`Il2CppArrayBase`, `Il2CppStructArray`, `Il2CppReferenceArray`, `Il2CppStringArray`), `Il2CppObjectBase.Cast`, `TryCast`, `Pointer`, `ObjectClass`, `DelegateSupport.ConvertDelegate`, `Il2CppType.Of`, `Il2CppClassPointerStore`, `IL2CPP` natives, `Il2CppException`, `ClassInjector.RegisterTypeInIl2Cpp` (1), `Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod` (2). The lower referenced version binds to the higher one: seen in the game in R-3 (ADR-005).

## Interop names (R-3)

The mods reference the game through MelonLoader's interop, BepInEx generates its own in `BepInEx/interop`:

- 23 Unity and game assemblies keep their name in both (`Assembly-CSharp`, `Assembly-CSharp-firstpass`, `Il2Cppmscorlib`, `UnityEngine.*`, `Unity.*`).
- 17 third-party assemblies carry an `Il2Cpp` prefix on MelonLoader's side only: `Il2CppFunselektor.FunCore.Runtime` (9 mods), `Il2CppFusion.Runtime` (6), `Il2CppFMODUnity` (5), `Il2CppFusion.Sockets`, `Il2CppDistantLands.Cozy.Runtime` (2 each), then one mod each: `Il2CppFusion.Realtime`, `Il2CppPhoton.Realtime`, `Il2CppCinemachine`, `Il2CppOSA.Core`, `Il2CppNobi.UiRoundedCorners`, `Il2CppJBooth.MicroSplat.Core`, `Il2CppGPUInstancerPro.Core`, `Il2CppGPUInstancerPro.TerrainModule`, `Il2CppHBAO.Universal.Runtime`, `Il2CppOccaSoftware.Buto.Runtime`, `Il2CppTND.Upscaling.Framework.Runtime.URP`, `Il2Cppsc.stylizedwater3.runtime`.
- Type references, 1018 in all: 563 have the same full name in BepInEx's interop; 455 are found there once the `Il2Cpp` prefix is taken off the namespace (`Il2Cpp.AchievementCatalog` for a type of the global namespace, `Il2CppProximityChat.VoiceEmitter`), 351 of them in assemblies that keep their name, such as `Assembly-CSharp`; none is missing. `Il2CppSystem` (Il2Cppmscorlib) is the same in both and keeps its prefix.
- Member references were not compared.
