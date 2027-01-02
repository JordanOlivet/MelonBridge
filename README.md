# MelonBridge

A BepInEx 6 (IL2CPP) plugin that runs MelonLoader mods without MelonLoader. It provides the MelonLoader API that the mods call, implemented on top of BepInEx, so one loader runs both kinds of mods.

Status: early. The MelonLoader API grows one mod at a time: only what a mod we run actually calls is implemented (ADR-001). See `docs/STATUS.md` and `docs/ROADMAP.md`.

What was tried, in Over the Hill:

| Game version | State |
|--------------|-------|
| Windows | 12 MelonLoader mods load and ran in a play session; not every feature was tested |
| Native Linux (Steam Deck) | Dynamic Weather loads, its native hook installs and a short drive works. Gunther's Performance Plus crashes the game at its start. The other mods were not tried |
| Windows version through Proton | not tried |

Multiplayer has not been verified on any of them.

## Install

**The easy way, for Over the Hill**: [OTH Launcher](https://github.com/JordanOlivet/oth-launcher) finds the game, then installs and updates BepInEx and MelonBridge for you. Tick MelonBridge in its list: it is off by default. Then do steps 3 and 4 below. On Linux, also copy the launch option it shows into the game's properties in Steam: without it, the mods do not load.

By hand, with the game closed:

1. Unzip [BepInEx 6 IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) into the game folder, build 794: `BepInEx-Unity.IL2CPP-win-x64` for the Windows version, `BepInEx-Unity.IL2CPP-linux-x64` for the native Linux one. Build 788 works on Windows, but crashes the native Linux game at its start.
2. Unzip `MelonBridge-<version>.zip` of the [latest release](https://github.com/JordanOlivet/MelonBridge/releases/latest) into the game folder. It puts its DLLs in `BepInEx/plugins/MelonBridge/`.
3. Put the MelonLoader mods in `Mods/`, in the game folder.
4. If MelonLoader is installed, turn it off: `disable = true` in `UserData/Loader.cfg`.
5. On native Linux only, allow BepInEx's script to run (`chmod +x run_bepinex.sh` in the game folder), and set the game's launch option in Steam:

   ```sh
   ./run_bepinex.sh %command%
   ```

The first start takes a few minutes, while BepInEx prepares the game. `BepInEx/LogOutput.log` then shows `MelonBridge <version> loaded`, a line per mod and `N mod(s) loaded`.

On native Linux, the game sometimes crashes while it starts, with or without MelonBridge: start it again. The cause is in BepInEx's hook library, and a [fix](https://github.com/BepInEx/Dobby/pull/18) is proposed there.

## Build

It needs the .NET 10 SDK or a later one.

- On Windows, run `build.bat` (a double-click works): it builds in Release and gathers in `output/` the four DLLs the game needs, `MelonBridge.dll`, `MelonBridge.Core.dll`, `MelonLoader.dll` and `Tomlet.dll`. Copy them to `BepInEx/plugins/MelonBridge/` in the game folder.
- On Linux, `dotnet build MelonBridge.slnx -c Release` builds the first three in `src/MelonBridge/bin/Release/net6.0/`; `Tomlet.dll` is in the NuGet cache, `~/.nuget/packages/samboy063.tomlet/6.2.0/lib/net6.0/`.

## License

MIT, see `LICENSE`. MelonLoader is a separate project by LavaGang, under the Apache License 2.0; this repository holds none of its code.
