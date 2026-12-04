# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI.
- The plugin loads the MelonLoader mods of `<game>/Mods` and runs their lifecycle callbacks under BepInEx (R-4, ADR-006): proven in the game with a test mod built against MelonLoader 0.7.3. `MelonLogger` writes to BepInEx's log, one source per mod (R-5, ADR-008). `MelonPreferences` reads and writes MelonLoader's `UserData/MelonPreferences.cfg` (R-6, ADR-009). Harmony works as under MelonLoader: each melon's `HarmonyInstance` and the automatic patching of its `[HarmonyPatch]` classes (R-7, ADR-010). `NativeHook` attaches through BepInEx's Dobby (R-9, ADR-011). All 12 of the user's enabled mods load and run to the main menu, and no inventoried mod misses a MelonLoader member; what remains is R-8, the mods' features checked in play.
- Tests: unit and integration in `dotnet test`, run by the check and CI; the hot path's benchmark gives 186.5 ns per frame for 13 melons.
- The MelonLoader mods to run are inventoried in `docs/mod-inventory.md`: 13 mods of Over the Hill, with the API each one calls (`uv run tools/mod_inventory.py <Mods folder>` regenerates it).
- How a mod built against MelonLoader's interop runs on BepInEx's is decided (ADR-005): the loader rewrites the `Il2Cpp` prefixes away when it loads the mod. Proven by a spike, in the game; the rewriter is in the loader since R-4.
