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

    /// The path is made absolute when given: a mod's relative path must not depend on the current folder at quit.
    public PreferencesFile(string path)
    {
        Path = string.IsNullOrEmpty(path) ? path : System.IO.Path.GetFullPath(path);
    }

    public string Path { get; }

    /// Set when the file could not be read or written: it is then never written, so a file the bridge does
    /// not understand is not replaced by defaults.
    public bool WasError { get; set; }

    public void Load()
    {
        if (WasError || !File.Exists(Path))
            return;
        document = TomlParser.ParseFile(Path);
    }

    /// Writes through a temporary file swapped in at the end, so a game killed mid-write leaves the old
    /// file whole. True when the file was written.
    public bool Save()
    {
        if (WasError)
            return false;
        var temporary = Path + ".tmp";
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(temporary, document.SerializedValue);
            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            WasError = true;
            MelonLogger.ReportFailure($"Preferences could not be written to {Path}, it will not be written again this session: {error.Message}");
            if (File.Exists(temporary))
                File.Delete(temporary);
            return false;
        }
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

    /// Removes an entry's key, as MelonLoader's rename does when an entry takes an old identifier's value.
    public void Remove(string category, string key)
    {
        if (!document.ContainsKey(category))
            return;
        try
        {
            var entries = document.GetSubTable(category).Entries;
            entries.Remove(key);
            entries.Remove(QuoteKey(key));
        }
        catch (TomlTypeMismatchException)
        {
            // The category's name holds a value, not a table: no key to remove.
        }
    }

    private static string QuoteKey(string key) => key.Contains('"', StringComparison.Ordinal) ? $"'{key}'" : $"\"{key}\"";
}
