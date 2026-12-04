# ADR-005 — Rewrite MelonLoader's interop names to BepInEx's when loading a mod

**Date**: 2026-12-04 · **Status**: accepted

MelonLoader and BepInEx both generate the game's interop assemblies with Il2CppInterop, but name them differently: MelonLoader puts an `Il2Cpp` prefix on third-party assemblies (`Il2CppFMODUnity`, BepInEx `FMODUnity`) and on the namespaces of game types (`Il2Cpp.MainMenuMusicManager` for a type of the global namespace, `Il2CppFMODUnity.RuntimeManager`). A MelonLoader mod references MelonLoader's names; under BepInEx only BepInEx's exist. ADR-001 left this open until a spike (R-3, journal `2026-12-04-r3-interop-names.md`).

## Decision

- The bridge rewrites each mod in memory before loading it, with Mono.Cecil (in `BepInEx/core`), then loads the result with `Assembly.Load(byte[])`.
- A name is kept when BepInEx's interop already has it, and loses its `Il2Cpp` prefix only otherwise. Some prefixed names exist on both sides: the `Il2Cppmscorlib` and `Il2CppSystem` assemblies, the namespaces `Il2CppSystem`, `Il2CppMono.*` and `Il2CppMicrosoft.*` (`Il2CppMicrosoft.CodeAnalysis` is in 22 assemblies of each interop, `Assembly-CSharp` among them).
- An assembly reference: kept when `BepInEx/interop` has a file of that name; otherwise renamed when the name without its prefix is one (`Il2CppFMODUnity` becomes `FMODUnity`); otherwise left alone (`System.*`, `MelonLoader`, `0Harmony`, `Il2CppInterop.*`).
- A type reference into an assembly of `BepInEx/interop`, renamed or not (`Assembly-CSharp` and `Unity.*` keep their names but not their types' namespaces): kept when that assembly defines its full name; otherwise its namespace loses the prefix (`Il2Cpp` becomes the global namespace, `Il2Cpp.X` becomes `X`, `Il2CppX` becomes `X`) when that names a type there; otherwise left alone, and reported as missing.
- A nested type reference carries no namespace: only its outermost type is renamed. A generic instantiation is a signature over type references, renamed through them.
- The `System.Type` arguments of custom attributes (`[HarmonyPatch(typeof(Il2Cpp.X), ...)]`) are stored as assembly-qualified names (`Il2CppFMODUnity.RuntimeManager, Il2CppFMODUnity, Version=...`): the type, its assembly, its generic arguments and its nested types follow the same rules.
- Rewriting takes a few tens of milliseconds a mod, at load: no cache on disk.

## Evidence

- Offline, the 13 mods of `docs/mod-inventory.md` rewritten then resolved against `BepInEx/interop`: 11 resolve every type and member reference; of the 9 318 references of the 13 (type and member reference tables, every scope), 5 fail, a type and four members that MelonLoader's interop lacks as much as BepInEx's (removed or renamed by a game update since WetWorld and OverTheHillUnlimited were built). 3 to 114 ms a mod, the first one carrying the JIT's start.
- In the game, under BepInEx alone: a probe built against MelonLoader's interop was rewritten in 43 ms, loaded, reached `MainMenuMusicManager` and `FMODUnity.RuntimeManager` through Il2CppInterop (it references 1.5.1.0 and ran on BepInEx's 1.5.3.0), and its `[HarmonyPatch]` postfix on `MainMenuMusicManager.Awake` ran in the main menu.

## Limits

- Names inside strings are not rewritten: a mod that looks a type up by name (`Assembly.GetType("Il2Cpp." + name)`, OTHCarStats' upgrade dump) gets `null`. Handled per mod when one matters.
- A mod built against an older game version fails on what the game removed, as it would under MelonLoader.
- The loaded mod has no file location and no debug symbols: stack traces have no line numbers.

## Rejected alternatives

- Facade assemblies with `[TypeForwardedTo]`: a forward keeps the full type name, so it cannot take the prefix off a namespace.
- Loading MelonLoader's interop beside BepInEx's: both hold an `Assembly-CSharp` with the same name and different namespaces; it needs MelonLoader installed to generate them at each game update; and each native class would have two managed wrappers.
- Generating BepInEx's interop with MelonLoader's prefixes: it would break the BepInEx plugins, which use the unprefixed names.
- Rewriting to a cache on disk: not needed at this speed, and one more state to keep in step with the game and the mods.

## Consequences

- After the rewrite, the loader can resolve every reference of a mod and name the missing ones before running it, which gives ADR-001's report of what a mod lacks.
