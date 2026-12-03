# MelonBridge

A BepInEx 6 (IL2CPP) plugin that runs MelonLoader mods without MelonLoader. It provides the MelonLoader API that the mods call, implemented on top of BepInEx, so one loader runs both kinds of mods.

Status: early. The plugin builds and logs that it loaded; it does not load any MelonLoader mod yet. See `docs/STATUS.md` and `docs/ROADMAP.md`.

The MelonLoader API grows one mod at a time: only what a mod we run actually calls is implemented (ADR-001).

## Build

```sh
dotnet build MelonBridge.slnx -c Release
```

The plugin is `src/MelonBridge/bin/Release/net6.0/MelonBridge.dll`; copy it to `BepInEx/plugins/` in the game folder.

## License

MIT, see `LICENSE`. MelonLoader is a separate project by LavaGang, under the Apache License 2.0; this repository holds none of its code.
