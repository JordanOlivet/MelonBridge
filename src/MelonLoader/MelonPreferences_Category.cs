using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader.Preferences;

namespace MelonLoader;

/// A table of the preferences file, holding a mod's entries.
public class MelonPreferences_Category
{
    public readonly List<MelonPreferences_Entry> Entries = new();

    internal MelonPreferences_Category(string identifier, string? displayName, bool isHidden)
    {
        Identifier = identifier;
        DisplayName = displayName ?? identifier;
        IsHidden = isHidden;
    }

    public string Identifier { get; }

    public string DisplayName { get; }

    public bool IsHidden { get; }

    /// The category's own file after SetFilePath, otherwise MelonPreferences.cfg.
    internal PreferencesFile? OwnFile { get; private set; }

    internal PreferencesFile File => OwnFile ?? MelonPreferences.DefaultFile;

    /// A new entry, its value read from the file when the file has it (the file wins over the default).
    public MelonPreferences_Entry<T> CreateEntry<T>(string identifier, T default_value, string? display_name = null, string? description = null, bool is_hidden = false, bool dont_save_default = false, ValueValidator? validator = null, string? oldIdentifier = null)
    {
        if (Entries.Any(entry => entry.Identifier == identifier))
            throw new InvalidOperationException($"Calling CreateEntry for {display_name ?? identifier} when it already exists");
        if (validator != null && !validator.IsValid(default_value!))
            throw new ArgumentException($"Default value {default_value} of {Identifier}.{identifier} is not valid", nameof(default_value));
        var entry = new MelonPreferences_Entry<T>(this, identifier, default_value, display_name, description, is_hidden, dont_save_default, validator);
        Entries.Add(entry);
        var raw = File.Get(Identifier, identifier) ?? (oldIdentifier != null ? File.Get(Identifier, oldIdentifier) : null);
        if (raw != null)
            entry.Load(raw);
        return entry;
    }

    public MelonPreferences_Entry<T>? GetEntry<T>(string identifier) => (MelonPreferences_Entry<T>?)Entries.FirstOrDefault(entry => entry.Identifier == identifier);

    public void SaveToFile(bool printmsg = true)
    {
        WriteEntries();
        File.Save();
        if (printmsg)
            MelonLogger.Msg($"MelonPreferences Saved to {File.Path}");
    }

    public void LoadFromFile(bool printmsg = true) => MelonPreferences.LoadFileAndRefreshCategories(File, printmsg);

    /// A file of the category's own, loaded at once, as MelonLoader's one-argument overload does.
    public void SetFilePath(string filepath)
    {
        OwnFile = string.IsNullOrEmpty(filepath) || MelonPreferences.IsDefaultPath(filepath) ? null : MelonPreferences.FileFor(filepath);
        MelonPreferences.LoadFileAndRefreshCategories(File, printmsg: true);
    }

    internal void WriteEntries()
    {
        foreach (var entry in Entries.Where(entry => !(entry.DontSaveDefault && entry.IsDefault)))
            File.Put(Identifier, entry.Identifier, entry.Save());
    }

    internal void RefreshFrom(PreferencesFile file)
    {
        if (File != file)
            return;
        foreach (var entry in Entries)
        {
            if (file.Get(Identifier, entry.Identifier) is { } raw)
                entry.Load(raw);
        }
    }
}
