# ADR-002 — C# on net6.0, BepInEx 6 be.788 from NuGet, no game or mod files in the repository

**Date**: 2026-12-04 · **Status**: accepted

## Decision

- The plugin is C#, targeting `net6.0`: BepInEx 6 IL2CPP hosts its own CoreCLR 6 (6.0.7 in Over the Hill), so a plugin cannot use a later runtime. `CheckEolTargetFramework` is off because net6.0 is out of support, and that warning would fail the build (ADR-003).
- It builds against `BepInEx.Unity.IL2CPP` 6.0.0-be.788, the build installed in Over the Hill, from the BepInEx NuGet feed, compile-time only: the game's BepInEx provides the assemblies at run time. Its dependency on a Cpp2IL development build needs the Samboy feed; both feeds are in `nuget.config`.
- The SDK is .NET 10, pinned to its band in `global.json`; the solution is `MelonBridge.slnx`, the XML format, which the white space check can read (a `.sln` indents with tabs).
- Nothing from a game or a third-party mod enters the repository: no game assembly, no interop assembly, no mod binary. `.gitignore` refuses every `*.dll`. The build must run in CI without a game; a need to compile against a game's interop assemblies gets its own decision.

## Rejected alternatives

- Referencing `BepInEx\core` and `BepInEx\interop` from the game folder, as a game-specific plugin would: the build would need the game installed, and CI could not run it.
- A later BepInEx build from the feed: the plugin would be compiled against an API newer than the one it runs on. The version follows the game's install, raised on purpose.
