# ADR-009 — MelonPreferences in MelonLoader's file, with MelonLoader's TOML library

**Date**: 2026-12-04 · **Status**: accepted

Twelve of the thirteen inventoried mods keep their settings through `MelonPreferences` (R-2). Under MelonLoader they live in `UserData/MelonPreferences.cfg`, a TOML file that already holds the user's settings, and in a category's own file when a mod sets one (ModConfigurator: `UserData/ModConfigurator.cfg`).

## Decision

- The preferences follow MelonLoader 0.7.3 (read on GitHub: `Preferences/MelonPreferences*.cs`, `Preferences/IO/File.cs`, `Preferences/ValueValidator.cs`, `Melons/Events/MelonEvent.cs`): the file is read before the mods load and written when the game quits; an entry takes the file's value over its default, through its validator; a value change raises `OnEntryValueChanged(old, new)` once; `DontSaveDefault` leaves a default value out of the file; `SetFilePath(path)` gives a category its own file and loads it at once; keys the mods do not create stay in the file.
- The files are MelonLoader's: `<game>/UserData/MelonPreferences.cfg`, and a category's own path as the mod gives it.
- TOML through Tomlet 6.2.0 (MIT, NuGet `Samboy063.Tomlet`), the library and version MelonLoader 0.7.3 ships, with the same calls: a category's name passed as it is, an entry's key quoted. The file reads and writes as under MelonLoader. `Tomlet.dll` is deployed with the plugin.
- A file that cannot be read is never written, so a file the bridge does not understand is not replaced by defaults (MelonLoader does the same, except for one parse error it writes over). A file that cannot be written is reported and not tried again, and costs no other file; a value Tomlet cannot write costs only its entry; a null value is left out, as in MelonLoader.
- A file is written to a temporary file swapped in at the end, so a game killed while saving leaves the previous file whole.
- A category's own path is made absolute when given; a file no category uses any more is not written; one handler subscribed twice runs once, as in MelonLoader.
- Where MelonLoader is silent the bridge reports: a file value of the wrong type (the default is kept), a category name with a dot (Tomlet cannot place its entries; MelonLoader drops them; no inventoried mod uses one).
- Where MelonLoader 0.7.3 has a slip the bridge does what was meant: the static `MelonPreferences.CreateEntry` finds its category by the category's identifier (MelonLoader looks it up by the entry's).
- The preferences live in the `MelonLoader` assembly, which keeps no BepInEx code (ADR-006); the core opens the file and saves it.

## Rejected alternatives

- A TOML library of our own or another one: the file's exact form (quoting, tables, comments) would drift from MelonLoader's, and the user's file is MelonLoader's.
- A file of the bridge's own: the user's settings are in MelonLoader's.

## Consequences

- While the bridge runs, it owns `UserData/MelonPreferences.cfg`: MelonLoader must stay off (as ADR-001 already needs).
- No file watcher: a file edited while the game runs is read again only when a mod calls `LoadFromFile`.
