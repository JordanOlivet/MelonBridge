---
name: melonloader-preferences
description: Use when editing MelonPreferences or Tomlet settings.
category: game-modding
---

# MelonPreferences in MelonBridge

Reproduce MelonLoader 0.7.3's preferences as its source does, read at tag v0.7.3 (`LavaGang/MelonLoader`, `MelonLoader/Preferences/`), never from memory (ADR-009). Check each call against the inventoried mods' own calls before coding it.

- Tomlet writes a dotted category name as nested tables but reads it back as one key: `OTH.QuickShift` throws `TomlNoSuchValueException` on read. No inventoried mod uses a dot. The bridge logs such an entry and does not write it; never hide the failure.
- A file the bridge cannot read is never written back, so defaults never replace the user's settings.
- `UserData/MelonPreferences.cfg` is read before the mods load and written at `OnApplicationQuit`. MelonLoader stays disabled (`disable = true` in `UserData/Loader.cfg`), or two writers share the file.
- `Tomlet.dll` is not in the plugin's build output: deploy it beside `MelonBridge.dll`, taken from the NuGet cache of `Samboy063.Tomlet` 6.2.0.
- Before an in-game run, copy `UserData` aside with its sha256; after the run, restore it when the run changed it, and say so in the report.
- Each rule gets a test seen failing once (`plant-bug-check-test`).
