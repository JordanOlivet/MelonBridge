@echo off
rem Builds MelonBridge in Release and gathers the four DLLs the game needs into output\,
rem to copy into <game>\BepInEx\plugins\MelonBridge\ (CLAUDE.md, "Run").
setlocal
cd /d "%~dp0"
set "STATUS=1"

set "BUILD=src\MelonBridge\bin\Release\net6.0"
rem Tomlet is a package of the MelonLoader project: the build does not copy it, so it comes from the NuGet cache,
rem at the version the project references.
set "TOMLET_VERSION="
for /f tokens^=4^ delims^=^" %%V in ('findstr /c:"Include=\"Samboy063.Tomlet\"" src\MelonLoader\MelonLoader.csproj') do set "TOMLET_VERSION=%%V"
if not defined TOMLET_VERSION (
    echo build.bat: no Samboy063.Tomlet version found in src\MelonLoader\MelonLoader.csproj
    goto end
)
set "PACKAGES=%NUGET_PACKAGES%"
if not defined PACKAGES set "PACKAGES=%USERPROFILE%\.nuget\packages"
set "TOMLET=%PACKAGES%\samboy063.tomlet\%TOMLET_VERSION%\lib\net6.0\Tomlet.dll"

dotnet build MelonBridge.slnx -c Release
rem Not "if errorlevel 1": the .NET host reports its own failures (no SDK found) with negative codes.
if %errorlevel% neq 0 (
    echo build.bat: the build failed, output\ left as it was
    goto end
)

if not exist "%TOMLET%" (
    echo build.bat: Tomlet.dll not found at "%TOMLET%"
    goto end
)

if not exist output mkdir output
del /q output\* 2>nul
for %%F in (MelonBridge.dll MelonBridge.Core.dll MelonLoader.dll) do (
    copy /y "%BUILD%\%%F" output\ >nul || (echo build.bat: could not copy %%F & goto end)
)
copy /y "%TOMLET%" output\ >nul || (echo build.bat: could not copy Tomlet.dll & goto end)

echo build.bat: output\ holds MelonBridge.dll, MelonBridge.Core.dll, MelonLoader.dll and Tomlet.dll %TOMLET_VERSION%
set "STATUS=0"

:end
rem A double-click runs cmd /c ""<script>" ": pause there, or the window closes before its last line is read.
echo(%cmdcmdline%| findstr /i /l /c:"/c \"\"" >nul && pause
exit /b %STATUS%
