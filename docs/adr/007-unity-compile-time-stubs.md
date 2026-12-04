# ADR-007 — Compile the plugin against our own stub of the Unity members it uses

**Date**: 2026-12-04 · **Status**: accepted

The plugin needs Unity: a component for the per-frame callbacks (a `MonoBehaviour` injected into IL2CPP), the scene callbacks, the game's company and product names. In the game these types live in BepInEx's interop assembly `UnityEngine.CoreModule`, generated from the game. ADR-002 keeps every game file out of the repository, and the BepInEx packages hold no Unity interop, so CI cannot compile against it.

## Decision

- `stubs/UnityEngine.CoreModule` is a project of ours that builds an assembly named `UnityEngine.CoreModule` holding only the signatures the plugin uses: `MonoBehaviour(IntPtr)`, `Application.companyName` and `productName`, the `Scene` struct with `buildIndex` and `name`, the `LoadSceneMode` enum. Its bodies throw: they never run.
- The plugin references it without copying it. In the game, BepInEx's interop assembly of the same name is the one loaded, and each reference binds to its real member by name and signature.
- A member joins the stub only when the plugin uses it, with the signature BepInEx's interop has for Unity 6000.0 (read from `BepInEx/interop` when it is added). The end-to-end run proves each one binds.

## Rejected alternatives

- Referencing `BepInEx/interop` from the game folder: the build would need the game, CI could not run it, and a game file's path would enter the project.
- Reflection for every Unity call (as the BepInEx plugins of the user's other projects find game types): a `MonoBehaviour` subclass cannot be written that way, and emitting one at run time is more code and more risk than a stub.

## Consequences

- A Unity update that changes one of these signatures fails at run time, not at build: the plugin logs a `MissingMethodException` at load. The end-to-end run after a game update catches it.
