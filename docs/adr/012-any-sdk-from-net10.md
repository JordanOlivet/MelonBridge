# ADR-012 — Build with the .NET 10 SDK or any later one

**Date**: 2027-01-01 · **Status**: accepted · amends ADR-002 and ADR-003

`global.json` accepted the .NET 10 SDK only: on a machine with the .NET 11 SDK alone, the build and the check stopped before compiling, though that SDK builds the project.

## Decision

- `global.json` keeps 10.0.100 as its floor and rolls forward with `major`: the .NET 10 SDK when it is installed (its oldest installed band), else the next one, never a preview (`allowPrerelease` false). .NET 10 is the floor because the tests target `net10.0`, which an older SDK cannot build.
- The language version and the analyzers' rule set, which the SDK would otherwise choose, are fixed in `Directory.Build.props`: `LangVersion` 14.0, and `AnalysisLevel` `10.0-recommended` as before. Raising either is a commit of its own, as ADR-003 says of the SDK band.
- The tests roll forward to a later runtime when .NET 10's is not installed.
- CI stays on .NET 10, the floor, at its latest band: `setup-dotnet` installs it in a folder of its own, since the runner image holds older bands that `major` would prefer.

## Consequence

The compiler, the analyzers' code and NuGet still come from the SDK, so a later one can bring a new warning, which fails the build on that machine: it is fixed in the code when it comes.

## Rejected alternatives

- `latestMajor`: it takes the highest SDK installed, so a machine that has .NET 10 would build with another SDK than CI's.
- No `global.json`: an older SDK would then start the build and fail on the target framework, with a less clear message.
- Tests on an older target, to accept the .NET 8 or 9 SDK: nothing needs it today, and .NET 10 is the long-term support version.
