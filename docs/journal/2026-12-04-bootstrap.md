# 2026-12-04 — Bootstrap

## Plan

- Goal: a private repository on the common rules, ready for the MelonLoader API layer chosen in ADR-001.
- Approach: the `project-bootstrap` skill. Settled with the user: name MelonBridge, MIT, private on GitHub, first commits straight to `main` (an empty repository has nothing to review against), merge by rebase only.
- Test level: none yet, no logic. The check and CI are seen failing on planted faults, then passing.
- Risks: the BepInEx NuGet packages must restore in CI without a game.

## Found

- Why not the existing loader (ADR-001): BepInEx.MelonLoader.Loader's last release, v2.1.0 of 2023-11-21, supports MelonLoader 0.5.7 and builds against BepInEx be.572 (read from its README and IL2CPP `.csproj` on GitHub).
- Over the Hill's install: BepInEx 6.0.0-be.788 (proxy `winhttp.dll`, Doorstop 4.5.0) and MelonLoader 0.7.3 (proxy `version.dll`), Unity 6000.0.75f1, IL2CPP.
- The MelonLoader names referenced by the two mods in `Mods/` were read with a byte grep of their DLLs, without decompiling: they are in `STATUS.md`.
- Interop names differ between the loaders: MelonLoader writes `Il2CppFMODUnity.dll` and namespace `Il2CppFMOD.Studio`, BepInEx writes `FMODUnity.dll`; `Assembly-CSharp.dll` keeps its name in both. OTHImprovedEngineSounds references `Il2CppFMODUnity` and `Il2CppFMOD.Studio`. Kept for R-3.
- `BepInEx.Unity.IL2CPP` be.788 depends on a Cpp2IL development build (`Samboy063.Cpp2IL.Core` 2022.1.0-development.1452) that is only on `nuget.samboy.dev`: restore fails with NU1603 as an error without that feed.

## Done

- Repository with `.gitattributes`, `.gitignore`, MIT license, README, `CLAUDE.md`, three ADRs, roadmap, status, this journal.
- Plugin skeleton `src/MelonBridge` (net6.0, BepInEx be.788 compile-time only), solution `MelonBridge.slnx`, SDK band pinned in `global.json`, analyzers as errors in `Directory.Build.props`.
- The check `tools/check.py` and its CI workflow.

## Verified

- Clean (Windows, SDK 10.0.404): `check: 6 steps passed`; the build gives `0 Avertissement(s)`, `0 Erreur(s)`.
- Each step seen failing once, with a fault planted then removed: a 601-line `Big.cs` (`601 lines, over the threshold of 600`), a second `003-*.md` (`number 3 is used by ...`), a second `R-2` in the roadmap (`R-2 is used on lines 8 and 23`), an unused import in a Python file (`F401`), `throw new System.Exception` in a C# file (`error CA2201`), a trailing space in a Python file (`trailing white space on 1 line`). The run with five faults ended `check: 5 of 6 steps failed`, and the white space fault `check: 1 of 6 steps failed: white space`. After removal: `check: 6 steps passed`.

- CI on GitHub (Ubuntu): the first push's run ended `check: 6 steps passed`, run 47230812397. The BepInEx and Samboy feeds restore there without a game.
- The repository is private, merges by rebase only, deletes merged branches.

## Not verified

- The plugin's load in the game: not launched, the user was installing mods in the game folder at the time.
- CI does not block a merge yet: that needs a required status check on `main`, which GitHub offers on a private repository only with a paid plan. To set when the plan allows it or the repository goes public.
