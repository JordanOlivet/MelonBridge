# Architecture Decision Records

One file per structuring decision, `NNN-title.md`. This index has one line per decision. Decisions are **binding**. A decision file is never rewritten: a new decision amends or supersedes it, and this index marks the old one.

- **Status** here says whether a decision still holds: `active`, or `superseded by NNN`. "amended by" names the later decisions that change a part of it: read them with it.
- The status line inside a file is the one it was written with.
- A file is one line per paragraph and per list item, with no hard wrap.
- To add a decision: take the next free number on your branch, write the file, add its line here, and mark the decisions it amends or supersedes. The check fails when two files share a number; the branch merged second renumbers its own at the rebase.

| ADR | Decision | Date | Status |
|-----|----------|------|--------|
| [001](001-melonloader-api-compatibility-layer.md) | Run MelonLoader mods through our own MelonLoader API layer on BepInEx | 2026-12-04 | active |
| [002](002-platform-and-build.md) | C# on net6.0, BepInEx 6 be.788 from NuGet, no game or mod files in the repository | 2026-12-04 | active, amended by 012 |
| [003](003-check-and-static-analysis.md) | The check: one Python script, .NET analyzers as errors, ruff | 2026-12-04 | active, amended by 012 |
| [004](004-mod-metadata-reading.md) | Read the mods' metadata with dnfile, test the tools with pytest | 2026-12-04 | active |
| [005](005-rewrite-interop-names-on-load.md) | Rewrite MelonLoader's interop names to BepInEx's when loading a mod | 2026-12-04 | active |
| [006](006-assemblies-and-loading.md) | Three assemblies, and how mods are loaded and called | 2026-12-04 | active, amended by 010 |
| [007](007-unity-compile-time-stubs.md) | Compile the plugin against our own stub of the Unity members it uses | 2026-12-04 | active |
| [008](008-melonlogger-on-bepinex-log.md) | MelonLogger writes to BepInEx's log, one source per section | 2026-12-04 | active |
| [009](009-melonpreferences-with-tomlet.md) | MelonPreferences in MelonLoader's file, with MelonLoader's TOML library | 2026-12-04 | active |
| [010](010-harmony-instance-and-automatic-patching.md) | One Harmony instance per melon, and MelonLoader's automatic patching | 2026-12-04 | active |
| [011](011-native-hooks-with-dobby.md) | NativeHook attaches through the Dobby that BepInEx ships | 2026-12-04 | active |
| [012](012-any-sdk-from-net10.md) | Build with the .NET 10 SDK or any later one | 2027-01-01 | active |
