using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonLoader.Preferences;

namespace MelonLoader;

/// MelonLoader 0.7.3's preferences: categories of typed entries in TOML files, MelonPreferences.cfg by
/// default (ADR-009). The file is read before the mods load and written when the game quits.
public static class MelonPreferences
{
    public static readonly List<MelonPreferences_Category> Categories = new();

    private static readonly List<PreferencesFile> Files = new();

    // Before the bridge opens the file: nothing is read or written.
    internal static PreferencesFile DefaultFile { get; private set; } = new(string.Empty) { WasError = true };

    public static MelonPreferences_Category CreateCategory(string identifier) => CreateCategory(identifier, null);

    /// The existing category when one has this identifier, as in MelonLoader.
    public static MelonPreferences_Category CreateCategory(string identifier, string? display_name)
    {
        if (GetCategory(identifier) is { } existing)
            return existing;
        var category = new MelonPreferences_Category(identifier, display_name, isHidden: false);
        Categories.Add(category);
        return category;
    }

    public static MelonPreferences_Category? GetCategory(string identifier) => Categories.FirstOrDefault(category => category.Identifier == identifier);

    // MelonLoader 0.7.3 looks its category up by the entry's identifier, a slip; the bridge uses the category's.
    public static MelonPreferences_Entry<T> CreateEntry<T>(string category_identifier, string entry_identifier, T default_value, string? display_name = null, string? description = null, bool is_hidden = false, bool dont_save_default = false, ValueValidator? validator = null) =>
        CreateCategory(category_identifier).CreateEntry(entry_identifier, default_value, display_name, description, is_hidden, dont_save_default, validator);

    /// Every category into its file, then every file to disk. One line per file written, so the log proves the
    /// save at quit ran; MelonLoader prints "Preferences Saved!" once, even when a file failed. A failed file has
    /// its own line from PreferencesFile.
    public static void Save()
    {
        foreach (var category in Categories)
            category.WriteEntries();
        foreach (var file in Files.Prepend(DefaultFile).Distinct())
        {
            if (file.Save())
                MelonLogger.Msg($"MelonPreferences Saved to {file.Path}");
        }
    }

    /// Called by the bridge once, before any mod loads. True when the file was read (or does not exist yet).
    internal static bool Initialize(string defaultFilePath)
    {
        Categories.Clear();
        Files.Clear();
        DefaultFile = new PreferencesFile(defaultFilePath);
        return Load(DefaultFile);
    }

    internal static bool IsDefaultPath(string path) => DefaultFile.Path.Length > 0 && SamePath(path, DefaultFile.Path);

    internal static PreferencesFile FileFor(string path)
    {
        var existing = Files.FirstOrDefault(file => SamePath(file.Path, path));
        if (existing != null)
            return existing;
        var file = new PreferencesFile(path);
        Files.Add(file);
        return file;
    }

    /// A file no category points to any more is not written at quit, as in MelonLoader.
    internal static void ReleaseIfUnused(PreferencesFile file)
    {
        if (!Categories.Any(category => category.OwnFile == file))
            Files.Remove(file);
    }

    private static bool SamePath(string left, string right) => string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

    internal static void LoadFileAndRefreshCategories(PreferencesFile file, bool printmsg)
    {
        if (!Load(file))
            return;
        foreach (var category in Categories)
            category.RefreshFrom(file);
        if (printmsg)
            MelonLogger.Msg($"MelonPreferences Loaded from {file.Path}");
    }

    private static bool Load(PreferencesFile file)
    {
        try
        {
            file.Load();
            return true;
        }
        catch (Exception error)
        {
            // Tomlet reports a malformed file with many exception types. The file is then never written,
            // so the user's settings are not replaced by defaults; MelonLoader does the same.
            file.WasError = true;
            MelonLogger.ReportFailure($"Preferences from {file.Path} could not be read, the file will not be written: {error}");
            return false;
        }
    }
}
