---
name: melonloader-api-surface
description: Use when a MelonLoader API member or NativeHook is checked.
category: game-modding
---

# MelonBridge exposes only the MelonLoader 0.7.3 members the mods reference

- Add a member only when an inventoried mod references it (ADR-006). Find the references with the offline gap check, then read the signature from the real `MelonLoader.dll` in the game's `MelonLoader/net6` folder, read-only. Never code a signature from memory or from a newer release.
- Native detours (`NativeHook<T>`) attach through the Dobby that BepInEx ships at `BepInEx/core/dobby.dll` (`libdobby.so` on Linux), called by the plugin; the `MelonLoader` assembly holds no native code (ADR-011). Contract details: `references/native-hook-contract.md`.
- A missing native library logs its failure and refuses the hook; it never throws into the mod, and the mod reads `IsHooked` false.
- Prove a native-hook change in the game: the start log shows `Native hooks through ...\BepInEx\core\dobby.dll` (`libdobby.so` on Linux), then the mod's own success line.
