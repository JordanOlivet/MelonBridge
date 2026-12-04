namespace MelonLoader.Utils;

/// MelonLoader's folders, as the mods use them. Only what an inventoried mod reads exists.
public static class MelonEnvironment
{
    /// `<game>/UserData`, MelonLoader's folder for the mods' files; set by the bridge before any mod loads.
    public static string UserDataDirectory { get; internal set; } = string.Empty;
}
