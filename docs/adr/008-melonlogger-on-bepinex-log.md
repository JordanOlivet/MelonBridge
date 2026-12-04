# ADR-008 — MelonLogger writes to BepInEx's log, one source per section

**Date**: 2026-12-04 · **Status**: accepted

Twelve of the thirteen inventoried mods log through MelonLoader's `MelonLogger` (R-2), and four subscribe to its callbacks to see every mod's lines. Under MelonLoader the lines go to its console and `MelonLoader/Latest.log`; under the bridge they must go somewhere the user reads.

## Decision

- `MelonLogger` follows MelonLoader 0.7.3 (read on GitHub, `MelonLoader/Utils/MelonLogger.cs`): a melon's `LoggerInstance` is created at registration and named after `Info.Name`; an `Instance` puts underscores for the spaces of its name; a static `Msg`, `Warning` or `Error` logs under the name of the first melon whose assembly is on the call stack, or under no section; a null text is written `null`.
- Each section is a BepInEx log source of that name (`[Info   :Wet_World] …`); lines with no section go to a source named `MelonLoader`. `Msg` is BepInEx's Info level, `Warning` Warning, `Error` Error.
- The callbacks keep MelonLoader's arguments: `MsgDrawingCallbackHandler(section color, text color, section, text)` for `Msg` only, `WarningCallbackHandler(section, text)` and `ErrorCallbackHandler(section, text)`. Each subscriber is called on its own: one that throws is reported under `MelonLoader` and costs neither the line nor the other subscribers.
- The `MelonLoader` assembly holds no BepInEx code (ADR-006): it writes to an internal sink that the core connects to the plugin's sources.
- A melon callback that throws is reported through that melon's `LoggerInstance.Error`, as MelonLoader reports it, so the error callbacks see it.

## Rejected alternatives

- One BepInEx source for every mod, the section in the text: BepInEx's log already names a source per line, and its filters work per source.
- Writing MelonLoader's `Latest.log`: the user reads BepInEx's log for every other plugin.

## Consequences

- A melon logs under two sources when it uses both `LoggerInstance` (`Wet_World`) and static calls (`Wet World`), as its lines carry two section names under MelonLoader.
- The static calls walk the stack on every line, as MelonLoader's do.
