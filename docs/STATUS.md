# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI.
- The plugin is a skeleton: it builds against BepInEx 6 be.788 and logs `MelonBridge 0.1.0 loaded`. It loads no MelonLoader mod yet.
- No test project yet: it comes with the first logic (R-4).
- The MelonLoader mods to run are inventoried in `docs/mod-inventory.md`: 13 mods of Over the Hill, with the API each one calls (`uv run tools/mod_inventory.py <Mods folder>` regenerates it).
- How a mod built against MelonLoader's interop runs on BepInEx's is decided (ADR-005): the loader rewrites the `Il2Cpp` prefixes away when it loads the mod. Proven by a spike, in the game; the rewriter itself comes with R-4.
