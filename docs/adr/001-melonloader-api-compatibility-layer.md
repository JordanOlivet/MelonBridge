# ADR-001 — Run MelonLoader mods through our own MelonLoader API layer on BepInEx

**Date**: 2026-12-04 · **Status**: accepted

The user plays IL2CPP Unity games (Over the Hill first) with BepInEx 6 plugins, and wants to use mods written for MelonLoader in the same game, in the same session.

## Decision

MelonBridge is a BepInEx 6 IL2CPP plugin that provides the public API of MelonLoader that the mods call (`MelonMod`, `MelonLogger`, `MelonPreferences`, the attributes, the lifecycle callbacks and so on), implemented on top of BepInEx, and loads the MelonLoader mods itself.

- The API grows one mod at a time: a type or member exists only when a mod we run calls it (YAGNI). Which mods, and which API each calls, is the inventory of the roadmap.
- The API is written from MelonLoader's public surface: names, signatures, documented behavior. MelonLoader's source (Apache-2.0) may be read to match a behavior; code copied from it keeps its license notice and is marked as such.
- The mods themselves are third-party and closed: no decompiled code of a mod is committed, and no mod binary (ADR-002). Reading which MelonLoader names a mod references is allowed: that is the API we must provide.

## Rejected alternatives

- Running MelonLoader and BepInEx side by side, each with its own proxy DLL. Each starts its own .NET runtime in the game process (BepInEx its bundled CoreCLR 6, MelonLoader the system's hostfxr), which .NET does not support, and each runs its own Il2CppInterop and Harmony over the same IL2CPP domain.
- Updating the BepInEx.MelonLoader.Loader plugin (BepInEx organization, AGPL-3.0). Its last release, v2.1.0 of 2023-11, targets MelonLoader 0.5.7 and BepInEx be.572, before the move of both loaders to Il2CppInterop and CoreCLR; updating it means porting MelonLoader 0.7's whole managed core and replacing its native bootstrap, then doing it again at each MelonLoader release. It would give the full API at once, at about ten times the cost of the subset the mods use.
- Porting each MelonLoader mod to BepInEx by hand. We do not have their sources, and the user wants several of them.

## Consequences

- A MelonLoader mod that calls an API we do not provide fails to load; the bridge must say which member is missing, so the next mod's work is clear.
- The assembly the mods reference is named `MelonLoader`; the bridge provides one, with a version no lower than the one the mods were built against.
- The interop assemblies differ between the loaders: MelonLoader prefixes `Il2Cpp` on third-party assembly and namespace names (`Il2CppFMODUnity`, `Il2CppFMOD.Studio`), BepInEx does not (`FMODUnity`). How a mod built against MelonLoader's interop runs against BepInEx's is decided after a spike, in its own ADR.
