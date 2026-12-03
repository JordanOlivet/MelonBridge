# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI.
- The plugin is a skeleton: it builds against BepInEx 6 be.788 and logs `MelonBridge 0.1.0 loaded`. It loads no MelonLoader mod yet.
- No test project yet: it comes with the first logic (R-4).
- Known so far of the target mods (Over the Hill): OTHImprovedEngineSounds calls `MelonMod`, `MelonLogger`, `LoggerInstance`, `MelonPreferences`, `MelonInfo`, `MelonGame`, `OnInitializeMelon` and `OnUpdate`; OverTheHillUnlimited adds Harmony patches, `ClassInjector.RegisterTypeInIl2Cpp`, `MelonEvents`, `MelonEnvironment` and `OnLateInitializeMelon`. Both reference MelonLoader's `Il2Cpp`-prefixed interop names (R-3).

## Next

R-2 waits on the user, who is installing in Over the Hill every MelonLoader mod they want to use.
