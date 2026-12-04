# ADR-008 — MelonLogger writes to BepInEx's log, one source per section

**Date**: 2026-12-04 · **Status**: accepted

All thirteen inventoried mods log through MelonLoader's `MelonLogger` (R-2), and five subscribe to its callbacks to see every mod's lines. Under MelonLoader the lines go to its console and `MelonLoader/Latest.log`; under the bridge they must go somewhere the user reads.

## Decision

- `MelonLogger` follows MelonLoader 0.7.3 (read on GitHub, `MelonLoader/Utils/MelonLogger.cs`, and in the IL of its `MelonLoader.dll`): a melon's `LoggerInstance` is created at registration and named after `Info.Name`; an `Instance` puts underscores for the spaces of its name; a static `Msg`, `Warning` or `Error` logs under the name of a melon whose assembly holds one of the caller's three nearest frames (the frames of the `MelonLoader` assembly skipped), or under no section, as `MelonUtils.GetMelonFromStackTrace` looks at three frames; a null text is written `null`. The static calls are not inlined, so the caller's frame stays on the stack.
- Each section is a BepInEx log source of that name (`[Info   :Wet_World] …`); lines with no section go to a source named `MelonLoader`. `Msg` is BepInEx's Info level, `Warning` Warning, `Error` Error.
- The callbacks keep MelonLoader's arguments: `MsgDrawingCallbackHandler(section color, text color, section, text)` for `Msg` only, `WarningCallbackHandler(section, text)` and `ErrorCallbackHandler(section, text)`. Each subscriber is called on its own: one that throws is reported under `MelonLoader` and costs neither the line nor the other subscribers.
- The `MelonLoader` assembly holds no BepInEx code (ADR-006): it writes to an internal sink that the core connects to the plugin's sources, once per section even when two threads log a new section at once. A line logged before the sink is connected throws: the plugin connects it before any mod loads.
- A melon callback that throws is reported through that melon's `LoggerInstance.Error`, as MelonLoader reports it, so the error callbacks see it.

## Rejected alternatives

- One BepInEx source for every mod, the section in the text: BepInEx's log already names a source per line, and its filters work per source.
- Writing MelonLoader's `Latest.log`: the user reads BepInEx's log for every other plugin.

## Consequences

- A melon logs under two sources when it uses both `LoggerInstance` (`Wet_World`) and static calls (`Wet World`), as its lines carry two section names under MelonLoader.
- The static calls walk the stack on every line, as MelonLoader's do.
