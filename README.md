# MelonBridge

A BepInEx 6 (IL2CPP) plugin that runs MelonLoader mods without MelonLoader. It provides the MelonLoader API that the mods call, implemented on top of BepInEx, so one loader runs both kinds of mods.

Status: early. In Over the Hill on Windows, the 12 MelonLoader mods it was tried with load and ran in a play session; not every feature was tested, nor multiplayer. On the game's native Linux version, Dynamic Weather loads, its native hook installs and a short drive works; Gunther's Performance Plus crashes the game at its start. See `docs/STATUS.md` and `docs/ROADMAP.md`.

The MelonLoader API grows one mod at a time: only what a mod we run actually calls is implemented (ADR-001).

## Build

On Windows, run `build.bat` (a double-click works): it builds in Release and gathers in `output/` the four DLLs the game needs, `MelonBridge.dll`, `MelonBridge.Core.dll`, `MelonLoader.dll` and `Tomlet.dll`. Copy them to `BepInEx/plugins/MelonBridge/` in the game folder, put the MelonLoader mods in `Mods/`, and turn MelonLoader off (`disable = true` in `UserData/Loader.cfg`).

Elsewhere, `dotnet build MelonBridge.slnx -c Release` builds the first three in `src/MelonBridge/bin/Release/net6.0/`; `Tomlet.dll` is in the NuGet cache, `samboy063.tomlet/6.2.0/lib/net6.0/`.

## License

MIT, see `LICENSE`. MelonLoader is a separate project by LavaGang, under the Apache License 2.0; this repository holds none of its code.
