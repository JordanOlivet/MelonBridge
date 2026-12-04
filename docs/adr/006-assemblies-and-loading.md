# ADR-006 — Three assemblies, and how mods are loaded and called

**Date**: 2026-12-04 · **Status**: accepted

R-4 brings the bridge's first logic: finding the mods, loading them and calling their callbacks. The mods reference an assembly named `MelonLoader`; the logic must be testable without the game (common rules, "Pure core").

## Decision

- Three assemblies, deployed together in `BepInEx/plugins/MelonBridge/`:
  - `MelonLoader` (`src/MelonLoader`): the API the mods call, named and versioned as the one they reference (0.7.3.0, no public key: the mods reference it without one). Only members a mod uses exist (ADR-001). Its internals are open to the core and the tests only.
  - `MelonBridge.Core` (`src/MelonBridge.Core`): the loader, with no BepInEx and no Unity: the interop name rewriter (ADR-005), the reference check, the creation of the melons, the dispatch of their callbacks. It reads Mono.Cecil, which BepInEx ships in `BepInEx/core`; the plugin never deploys its own copy.
  - `MelonBridge` (`src/MelonBridge`): the BepInEx plugin, a thin layer: it reads the files, gives the core BepInEx's log and Unity's company and product names, and forwards Unity's callbacks.
- Mods are read from the game's `Mods` folder, the one MelonLoader reads, `*.dll` at its top level, in ordinal order of file names (MelonLoader orders by `MelonPriority`, which no inventoried mod sets, then takes the folder's order).
- A file is skipped, with a log line, when it is not a .NET assembly, has no `MelonInfo`, or has a `MelonGame` that does not match Unity's company and product names (MelonLoader's comparison: ordinal; a missing, empty or `UNKNOWN` developer or name matches any game).
- A mod whose loading throws anything (an attribute naming a type the game lost, an assembly that does not load) is logged with its file name and skipped; the next mods still load. A second melon with the name and author of one already loaded is skipped, as MelonLoader does.
- After the rewrite, every type and member reference is resolved (the runtime-provided accessors of multi-dimensional arrays excepted). A missing `MelonLoader` member is the bridge's gap: the mod is not loaded, and the error names every missing member. A missing member elsewhere is the mod's age, built against an older game: a warning names them and the mod loads, as it would under MelonLoader.
- Callbacks run as under MelonLoader 0.7.3: `OnInitializeMelon` when the plugin loads, `OnLateInitializeMelon` at the first `Start` of the plugin's Unity component, `OnUpdate`, `OnLateUpdate` and `OnGUI` from that component, added before the scene hooks so that a failed hook costs only the scene callbacks, the scene callbacks from Harmony prefixes on `SceneManager.Internal_SceneLoaded` and `Internal_SceneUnloaded` with `(buildIndex, name)`. `OnDeinitializeMelon` runs at `OnApplicationQuit`, as MelonLoader documents it (its 0.7.3 code was not seen calling it at quit).
- A callback that throws is logged and the others still run; the melon stays loaded. A repeating callback that keeps throwing is logged in full once, then once every thousand failures, so a broken `OnUpdate` does not write a line per frame.
- Only the melons that override a callback are called for it.

## Rejected alternatives

- One assembly for the API and the loader: the mods would see the loader's types, and an assembly named `MelonLoader` would hold BepInEx code.
- Not loading a mod that misses a game member: under MelonLoader such a mod runs and fails only where it uses the member; refusing it would remove features that still work.
- A folder of our own for the mods: the user's mods are already in `Mods`.

## Consequences

- Two mods that each embed the same third-party assembly load it twice, each from its own bytes: no inventoried mod does.
- A mod's stack traces have no line numbers: it is loaded from bytes (ADR-005).
