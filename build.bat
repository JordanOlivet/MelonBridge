@echo off
rem Builds MelonBridge in Release and gathers the four DLLs the game needs into output\,
rem to copy into <game>\BepInEx\plugins\MelonBridge\ (CLAUDE.md, "Run").
setlocal
cd /d "%~dp0"

set "BUILD=src\MelonBridge\bin\Release\net6.0"
rem Tomlet is a package of the MelonLoader project: the build does not copy it, so it comes from the NuGet cache.
rem Its version follows the PackageReference in src\MelonLoader\MelonLoader.csproj.
set "PACKAGES=%NUGET_PACKAGES%"
if not defined PACKAGES set "PACKAGES=%USERPROFILE%\.nuget\packages"
set "TOMLET=%PACKAGES%\samboy063.tomlet\6.2.0\lib\net6.0\Tomlet.dll"

dotnet build MelonBridge.slnx -c Release
if errorlevel 1 (
    echo build.bat: the build failed, output\ left as it was
    exit /b 1
)

if not exist "%TOMLET%" (
    echo build.bat: Tomlet.dll not found at %TOMLET%
    exit /b 1
)

if exist output rd /s /q output
mkdir output
for %%F in (MelonBridge.dll MelonBridge.Core.dll MelonLoader.dll) do (
    copy /y "%BUILD%\%%F" output\ >nul || (echo build.bat: could not copy %%F & exit /b 1)
)
copy /y "%TOMLET%" output\ >nul || (echo build.bat: could not copy Tomlet.dll & exit /b 1)

echo build.bat: output\ holds MelonBridge.dll, MelonBridge.Core.dll, MelonLoader.dll and Tomlet.dll
