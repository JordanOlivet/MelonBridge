using System;
using System.IO;
using Tomlet;
using Tomlet.Exceptions;
using Tomlet.Models;

namespace MelonLoader.Preferences;

/// One TOML file of preferences, read and written as MelonLoader 0.7.3's `Preferences/IO/File` does: a
/// category's name is passed to Tomlet as it is, an entry's key quoted; keys the mods do not create stay.
internal sealed class PreferencesFile
{
    private TomlDocument document = TomlDocument.CreateEmpty();

    public PreferencesFile(string path)
    {
        Path = path;
    }

    public string Path { get; }

    /// Set when the file could not be read: it is then never written, so a file the bridge does not
    /// understand is not overwritten with defaults.
    public bool WasError { get; set; }

    public void Load()
    {
        if (WasError || !File.Exists(Path))
            return;
        document = TomlParser.ParseFile(Path);
    }

    public void Save()
    {
        if (WasError)
            return;
        var directory = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(Path, document.SerializedValue);
    }

    public TomlValue? Get(string category, string key)
    {
        try
        {
            return document.ContainsKey(category) ? document.GetSubTable(category).GetValue(QuoteKey(key)) : null;
        }
        catch (TomlNoSuchValueException)
        {
            return null;
        }
        catch (TomlTypeMismatchException)
        {
            // The category's name holds a value, not a table: nothing to read for this entry.
            return null;
        }
    }

    public void Put(string category, string key, TomlValue value)
    {
        if (!document.ContainsKey(category))
            document.PutValue(category, new TomlTable());
        try
        {
            var table = document.GetSubTable(category);
            table.ForceNoInline = true;
            table.PutValue(QuoteKey(key), value);
        }
        catch (Exception error) when (error is TomlNoSuchValueException or TomlTypeMismatchException)
        {
            // Tomlet splits a category name with a dot into nested tables on write but not on read, so the
            // entry cannot be placed; MelonLoader ignores it silently, the bridge says so. No inventoried mod
            // names a category with a dot.
            MelonLogger.ReportFailure($"Preferences {category}.{key} could not be written to {Path}: {error.Message}");
        }
    }

    private static string QuoteKey(string key) => key.Contains('"', System.StringComparison.Ordinal) ? $"'{key}'" : $"\"{key}\"";
}
