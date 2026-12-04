using MelonLoader;

namespace MelonBridge.Core;

/// MelonLoader's preferences file, opened before the mods load and written when the game quits (ADR-009).
public static class Preferences
{
    public static void Open(string defaultFilePath) => MelonPreferences.Initialize(defaultFilePath);

    public static void Save() => MelonPreferences.Save();
}
