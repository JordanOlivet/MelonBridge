# Build script

The user asked for a script at the root that builds the project and puts the DLLs in an `output` folder, so they always know where to find them.

## Done

- `build.bat`: `dotnet build MelonBridge.slnx -c Release`, then `output/` emptied and filled with `MelonBridge.dll`, `MelonBridge.Core.dll`, `MelonLoader.dll` and `Tomlet.dll`. Tomlet comes from the NuGet cache (`NUGET_PACKAGES`, else `%USERPROFILE%\.nuget\packages`), because the build does not copy a package of the `MelonLoader` project; its version is written in the script and follows `src/MelonLoader/MelonLoader.csproj`. A failed build, a missing Tomlet or a failed copy prints a line and exits 1.
- `output/` in `.gitignore`. `.gitattributes` already checks `*.bat` out with CRLF.
- `CLAUDE.md` and the README name the script; the README's status line was stale (it said no mod loads) and was rewritten.

## Verified

- A run: `build.bat: output\ holds MelonBridge.dll, MelonBridge.Core.dll, MelonLoader.dll and Tomlet.dll`, exit 0, the four files in `output/`.
- The missing Tomlet, by a copy of the script with version 9.9.9: `build.bat: Tomlet.dll not found at …\samboy063.tomlet\9.9.9\lib\net6.0\Tomlet.dll`, exit 1, `output/` left as it was.

## Tried and ruled out

- Pointing `NUGET_PACKAGES` at a missing folder to test the missing Tomlet: `dotnet build` restores every package into it, so Tomlet is found. The test used a copy of the script with another version instead.
- Not chosen, not tried: letting the build copy the packages (`CopyLocalLockFileAssemblies`). It copies every package the plugin references, BepInEx's and HarmonyX among them, which the game already has.

## Not verified

- No automated test: a Windows batch file, run by hand. CI runs on Linux and does not run it.
