# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI.
- The plugin loads the MelonLoader mods of `<game>/Mods` and runs their lifecycle callbacks under BepInEx (R-4, ADR-006): proven in the game with a test mod built against MelonLoader 0.7.3. None of the user's 12 enabled mods loads yet: each misses MelonLoader members, which the log names (from 7 for UpgradeRefund to 39 for DynamicWeather); R-5 to R-7 and R-9 provide them.
- Tests: unit and integration in `dotnet test`, run by the check and CI; the hot path's benchmark gives 186.5 ns per frame for 13 melons.
- The MelonLoader mods to run are inventoried in `docs/mod-inventory.md`: 13 mods of Over the Hill, with the API each one calls (`uv run tools/mod_inventory.py <Mods folder>` regenerates it).
- How a mod built against MelonLoader's interop runs on BepInEx's is decided (ADR-005): the loader rewrites the `Il2Cpp` prefixes away when it loads the mod. Proven by a spike, in the game; the rewriter is in the loader since R-4.
