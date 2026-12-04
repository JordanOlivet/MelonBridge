using MelonLoader;

namespace MelonBridge.Core;

/// MelonLoader's preferences file, opened before the mods load and written when the game quits (ADR-009).
public static class Preferences
{
    /// True when the file was read, or does not exist yet; false when it could not be read (it is then never written).
    public static bool Open(string defaultFilePath) => MelonPreferences.Initialize(defaultFilePath);

    public static void Save() => MelonPreferences.Save();
}
