# 2026-12-04 — R-3: MelonLoader's interop names on BepInEx's interop

## Plan

- Goal: decide, on evidence, how a mod that references `Il2CppFMODUnity` and `Il2Cpp.X` runs on BepInEx's `FMODUnity` and `X`, in an ADR.
- Approach: rewrite each mod in memory at load with Mono.Cecil, the `Il2Cpp` prefix taken off game interop assembly references and the namespaces of their types (`Il2Cppmscorlib`, `Il2CppSystem` kept), then `Assembly.Load(bytes)`. Prove it offline on the 13 mods (every type and member reference resolved against `BepInEx/interop`, strings that name `Il2Cpp` types, time per mod), then in the game with a probe of our own built against MelonLoader's interop and loaded by temporary spike code in the plugin.
- Settled with the user: Cecil rather than AsmResolver (BepInEx and HarmonyX use it); the spike code is not committed, only the ADR and this journal (the rewriter, with its tests, comes with R-4); a probe of our own rather than a real mod, which needs the MelonLoader API.
- Test level: the offline counts and the game's log; no test committed, no code committed.
- Risks: reflection by name; `Assembly.Load(bytes)` and the Il2CppInterop 1.5.1 to 1.5.3 binding in the game.

## Found

- Type forwarding cannot do it: a forward keeps the type's full name, namespace included. Loading MelonLoader's interop beside BepInEx's cannot either: both hold an `Assembly-CSharp`.
- Offline (a console program on Cecil 0.11.4, `BepInEx/interop`, `BepInEx/core`, the game's `dotnet` and MelonLoader's `net6` as the resolver's folders): after the rewrite, 11 mods resolve every type and member reference; of the 9 318 references of the 13 (2 246 type references and 7 072 member references, every scope, `System` and `MelonLoader` included, hence more than R-2's 1 018 game type references), 9 313 resolve. Totals per mod in the run: Elevation 64 types and 106 members, ModConfigurator 183 and 489, GunthersPlus 318 and 1131, WetWorld 236 and 993 of 994, OverTheHillUnlimited 295 of 296 and 884 of 887, the others all resolved.
- The 5 failures are not the rewrite's: `CameraTerrainOffset.get_snowDisplacementScale` (WetWorld) and `Fusion.NetworkRunner/<StartGameModeCloud>d__481` with three of its members (OverTheHillUnlimited) are in neither interop; the game's current state machine is `d__486` in both. Those mods were built against an older game. OverTheHillUnlimited is the mod the user turned off because it crashed the game in some cases.
- Attribute `typeof` arguments matter: 114 rewritten in five mods (ModConfigurator 8, GunthersPlus 33, QuickShift 2, UpgradeRefund 3, OverTheHillUnlimited 68), the five that declare `[HarmonyPatch(typeof(...))]` classes.
- Strings: OTHCarStats builds a type name `"Il2Cpp." + name` and looks it up with `Assembly.GetType` (in `UpgradesDump.EffectTypeByName`, read from the names of the calls in that method only). The rewrite does not reach it: the lookup returns `null`, as the probe showed in the game. ModConfigurator's `"MelonLoader,Loader,Il2CppAssemblyGenerator"` is not a type name.
- Rewrite time: 3 to 114 ms a mod offline, the first carrying the JIT's start; 43 ms for the probe in the game.

## Review

The review before the pull request found:

- The spike's renaming rule took the prefix off every namespace starting with `Il2Cpp` but `Il2CppSystem`; `Il2CppMicrosoft.CodeAnalysis` exists under that name in 22 assemblies of each interop, and `Il2CppMono.*` and `Il2CppMicrosoft.Win32` in `Il2CppSystem`. No mod references them, so the counts stand, but ADR-005 now keeps a name BepInEx's interop already has and takes the prefix off only otherwise, for assemblies and types alike.
- ADR-005 now says which assemblies' types are renamed (`Assembly-CSharp` and `Unity.*` too), and how nested types, generic instantiations and attribute type names are handled.
- Counts: 11 mods resolve everything, not 12; the 9 318 references are now stated with their scope.
- `docs/mod-inventory.md` still had the Il2CppInterop binding "to verify in R-3": now verified.
- The rewriter is not in R-4's roadmap line: proposed to the user at the close.

## Done

- ADR-005, its index line, `CLAUDE.md`'s gotcha, STATUS, R-3 ticked.
- The spike's code (the rewriter, the offline check, the probe, the plugin's spike runner) stayed out of the repository, as settled. The plugin was rebuilt and installed for the test only, then removed from the game with the probe.

## Verified

- In the game (BepInEx alone, MelonLoader turned off in its configuration by the user), `BepInEx/LogOutput.log`:
  - `spike: rewrote the probe in 43 ms: 1 assembly refs, 3 type refs, 2 attribute types`
  - `spike: probe says context=Assembly.Load(byte[], ...) | Il2CppInterop=1.5.3.0 | gameType=MainMenuMusicManager | fmodType=FMODUnity.RuntimeManager | managedName=MainMenuMusicManager in Assembly-CSharp | byName(Il2Cpp.MainMenuMusicManager)=null`
  - `spike: patched MainMenuMusicManager.Awake, ContextUIMainMenuBackground.OnEnable`
  - `spike: patched MainMenuMusicManager.Awake ran on BackgroundMusic`

## Not verified

- A method call into a renamed third-party assembly in the game: the probe reached `FMODUnity.RuntimeManager`'s class through Il2CppInterop, but its call to `RuntimeManager.IsInitialized` sat in the `ContextUIMainMenuBackground.OnEnable` postfix, which never ran in the main menu. The offline resolution covers the member references of the five mods that call into FMOD.
- The real mods in the game: they need the MelonLoader API (R-4 to R-7).
