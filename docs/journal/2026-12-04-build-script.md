# Build script

The user asked for a script at the root that builds the project and puts the DLLs in an `output` folder, so they always know where to find them.

## Done

- `build.bat`: `dotnet build MelonBridge.slnx -c Release`, then `output/` emptied and filled with `MelonBridge.dll`, `MelonBridge.Core.dll`, `MelonLoader.dll` and `Tomlet.dll`. Tomlet comes from the NuGet cache (`NUGET_PACKAGES`, else `%USERPROFILE%\.nuget\packages`), because the build does not copy a package of the `MelonLoader` project; its version is read from the `PackageReference` of `src/MelonLoader/MelonLoader.csproj`. A version not found, a failed build, a missing Tomlet or a failed copy prints a line and exits 1, `output/` left as it was. A double-click pauses at the end, so the last line can be read; a run from a terminal or a script does not.
- `/output/` in `.gitignore`. `.gitattributes` already checks `*.bat` out with CRLF.
- `CLAUDE.md` and the README name the script; the README's status line was stale (it said no mod loads) and was rewritten.

## Verified

A Python script in the scratchpad ran the script and copies of it with one bug planted each, from `cmd.exe /c`, after the review's fixes:

- A run: `build.bat: output\ holds MelonBridge.dll, MelonBridge.Core.dll, MelonLoader.dll and Tomlet.dll 6.2.0`, exit 0, the four files in `output/`.
- No Tomlet reference in the project file: `build.bat: no Samboy063.Tomlet version found in src\MelonLoader\MelonLoader.csproj`, exit 1.
- Tomlet missing from the cache: `build.bat: Tomlet.dll not found at "…\samboy063.tomlet\6.2.0\lib\net0.0\Tomlet.dll"`, exit 1.
- The build exiting with a negative code (`cmd /c exit -2147450735`, as the .NET host does when no SDK is found): `build.bat: the build failed, output\ left as it was`, exit 1. With the first version's `if errorlevel 1`, the same run printed success and exited 0: the review's first defect, seen.
- A failed build (`Nope.slnx`): the same line, exit 1.
- Explorer's command line (`cmd.exe /c ""…\build.bat" "`): the success line, then `Appuyez sur une touche pour continuer...`; the run from `cmd.exe /c` did not pause.
- In each failure, `output/` kept its four files.

## Review

An agent without context reviewed the diff. Fixed: a negative exit code of `dotnet` passed as success (`if %errorlevel% neq 0` now); a double-click closed the window before its last line was read (a pause when the command line is Explorer's, `/c ""`); a `)` in the Tomlet path broke the error message (the path is quoted); Tomlet's version was written twice (read from the project file now, so a bump cannot copy the old DLL); `rd` then `mkdir` printed an error when Explorer held `output/` (the files are deleted instead); `output/` ignored at the root only. Left: the check's white space step does not cover `*.bat`, whose CRLF it might report.

## Tried and ruled out

- Pointing `NUGET_PACKAGES` at a missing folder to test the missing Tomlet: `dotnet build` restores every package into it, so Tomlet is found. The test used a copy of the script with another version instead.
- Not chosen, not tried: letting the build copy the packages (`CopyLocalLockFileAssemblies`). It copies every package the plugin references, BepInEx's and HarmonyX among them, which the game already has.

## Not verified

- No automated test: a Windows batch file, run by hand. CI runs on Linux and does not run it.
