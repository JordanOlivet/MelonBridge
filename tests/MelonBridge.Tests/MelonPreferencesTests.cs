using System;
using System.Collections.Generic;
using System.IO;
using MelonBridge.Core;
using MelonLoader;
using MelonLoader.Preferences;
using Xunit;

namespace MelonBridge.Tests;

public sealed class MelonPreferencesTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("melonbridge-preferences-").FullName;
    private readonly SectionLogs logs = SectionLogs.Connect();

    private string DefaultFile => Path.Combine(directory, "UserData", "MelonPreferences.cfg");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private void Open(string? content = null)
    {
        if (content != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DefaultFile)!);
            File.WriteAllText(DefaultFile, content);
        }
        Preferences.Open(DefaultFile);
    }

    [Fact]
    public void An_entry_takes_the_file_s_value_over_its_default_clamped_by_its_validator()
    {
        Open("[Elevation]\n\"Scale\" = 7\n\"Offset\" = 40\n");
        var category = MelonPreferences.CreateCategory("Elevation");

        var scale = category.CreateEntry("Scale", 1);
        var offset = category.CreateEntry("Offset", 0, validator: new ValueRange<int>(0, 10));
        var fresh = category.CreateEntry("Fresh", 3.5f);

        Assert.Equal((7, 10, 3.5f), (scale.Value, offset.Value, fresh.Value));
    }

    [Fact]
    public void Save_writes_the_entries_with_their_description_and_keeps_what_it_does_not_know()
    {
        Open("[OverTheHillUnlimited]\nMaxPlayers = 8\n");
        var category = MelonPreferences.CreateCategory("QuickShift", "Quick Shift");
        category.CreateEntry("Enabled", true, description: "Turns the mod on.");
        category.CreateEntry("Hidden", 5, dont_save_default: true);

        MelonPreferences.Save();

        var saved = File.ReadAllText(DefaultFile);
        Assert.Contains("MaxPlayers = 8", saved, StringComparison.Ordinal);
        Assert.Contains("# Turns the mod on.", saved, StringComparison.Ordinal);
        Assert.Contains("Enabled = true", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("Hidden", saved, StringComparison.Ordinal);
        Preferences.Open(DefaultFile);
        Assert.True(MelonPreferences.CreateCategory("QuickShift").CreateEntry("Enabled", false).Value);
    }

    [Fact]
    public void An_entry_of_a_category_named_with_a_dot_is_not_written_and_the_log_says_so()
    {
        Open();
        MelonPreferences.CreateCategory("OTH.QuickShift").CreateEntry("Enabled", true);

        MelonPreferences.Save();

        Assert.Contains(logs.Lines, line => line.Contains("Preferences OTH.QuickShift.Enabled could not be written", StringComparison.Ordinal));
    }

    [Fact]
    public void A_value_change_is_clamped_and_raised_once_with_the_old_and_new_values()
    {
        Open();
        var entry = MelonPreferences.CreateCategory("Weather").CreateEntry("Rain", 2, validator: new ValueRange<int>(0, 5));
        var changes = new List<string>();
        entry.OnEntryValueChanged.Subscribe((old, value) => changes.Add($"{old}->{value}"));
        entry.OnEntryValueChanged.Subscribe((old, value) => changes.Add($"first {old}->{value}"), priority: -1, unsubscribeOnFirstInvocation: true);

        entry.Value = 9;
        entry.Value = 5;
        entry.BoxedValue = 1;

        Assert.Equal(new[] { "first 2->5", "2->5", "1" }, new[] { changes[0], changes[1], entry.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        Assert.Equal(new[] { "first 2->5", "2->5", "5->1" }, changes);
    }

    [Fact]
    public void A_subscriber_that_throws_costs_the_others_nothing()
    {
        Open();
        var entry = MelonPreferences.CreateCategory("Weather").CreateEntry("Wind", 0);
        var seen = new List<int>();
        entry.OnEntryValueChanged.Subscribe((_, _) => throw new InvalidOperationException("planted subscriber failure"));
        entry.OnEntryValueChanged.Subscribe((_, value) => seen.Add(value));

        entry.Value = 3;

        Assert.Equal(new[] { 3 }, seen);
        Assert.Contains(logs.Lines, line => line.StartsWith($"{MelonLogging.UnsectionedSource}: error: A MelonEvent`2 subscriber threw", StringComparison.Ordinal));
    }

    [Fact]
    public void The_untyped_entry_serves_a_settings_screen()
    {
        Open();
        var category = MelonPreferences.CreateCategory("Car Stats");
        category.CreateEntry("Scale", 2, "Bar scale", "How wide the bars are.", is_hidden: true, validator: new ValueRange<int>(1, 4));

        var entry = Assert.Single(category.Entries);
        entry.BoxedValue = 3;
        var range = (IValueRange)entry.Validator!;

        Assert.Equal(("Scale", "Bar scale", "How wide the bars are.", true, typeof(int), "2"), (entry.Identifier, entry.DisplayName, entry.Description, entry.IsHidden, entry.GetReflectedType(), entry.GetDefaultValueAsString()));
        Assert.Equal((3, 1, 4), ((int)entry.BoxedValue!, (int)range.MinValue, (int)range.MaxValue));
        entry.ResetToDefault();
        Assert.Equal(2, entry.BoxedValue);
        Assert.Same(category, entry.Category);
        Assert.Same(entry, category.GetEntry<int>("Scale"));
    }

    [Fact]
    public void Categories_are_found_again_and_entries_are_created_once()
    {
        Open();
        var category = MelonPreferences.CreateCategory("Fast Travel");

        Assert.Same(category, MelonPreferences.CreateCategory("Fast Travel", "Other name"));
        Assert.Same(category, MelonPreferences.GetCategory("Fast Travel"));
        Assert.Null(MelonPreferences.GetCategory("Unknown"));
        Assert.Contains(category, MelonPreferences.Categories);
        Assert.Equal("Fast Travel", category.DisplayName);
        var entry = MelonPreferences.CreateEntry("Fast Travel", "Speed", 1.5);
        Assert.Same(category, entry.Category);
        Assert.Throws<InvalidOperationException>(() => category.CreateEntry("Speed", 2.0));
        Assert.Throws<ArgumentException>(() => category.CreateEntry("Bounded", 9, validator: new ValueRange<int>(0, 5)));
        Assert.Throws<ArgumentException>(() => new ValueRange<int>(5, 5));
    }

    [Fact]
    public void A_category_with_its_own_file_reads_and_writes_there_and_reloads_on_demand()
    {
        Open();
        var own = Path.Combine(directory, "UserData", "ModConfigurator", "settings.cfg");
        Directory.CreateDirectory(Path.GetDirectoryName(own)!);
        File.WriteAllText(own, "[Configurator]\n\"Opacity\" = 0.5\n");
        var category = MelonPreferences.CreateCategory("Configurator");
        var opacity = category.CreateEntry("Opacity", 1.0);

        category.SetFilePath(own);
        Assert.Equal(0.5, opacity.Value);
        opacity.Value = 0.25;
        category.SaveToFile(false);
        File.WriteAllText(own, File.ReadAllText(own).Replace("0.25", "0.75", StringComparison.Ordinal));
        category.LoadFromFile(false);

        Assert.Equal(0.75, opacity.Value);
        Assert.False(File.Exists(DefaultFile));
        Assert.Contains(logs.Lines, line => line.EndsWith($"MelonPreferences Loaded from {own}", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_that_cannot_be_read_is_never_overwritten()
    {
        const string Broken = "[Elevation\n\"Scale\" = = 3\n";
        Open(Broken);
        var scale = MelonPreferences.CreateCategory("Elevation").CreateEntry("Scale", 1);

        MelonPreferences.Save();

        Assert.Equal(1, scale.Value);
        Assert.Equal(Broken, File.ReadAllText(DefaultFile));
        Assert.Contains(logs.Lines, line => line.Contains("could not be read, the file will not be written", StringComparison.Ordinal));
    }

    [Fact]
    public void A_null_value_is_left_out_and_does_not_stop_the_save()
    {
        Open();
        var category = MelonPreferences.CreateCategory("Car Stats");
        category.CreateEntry<string?>("Label", "a").Value = null;
        category.CreateEntry("Scale", 2);

        MelonPreferences.Save();

        var saved = File.ReadAllText(DefaultFile);
        Assert.Contains("Scale = 2", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("Label", saved, StringComparison.Ordinal);
        Assert.DoesNotContain(logs.Lines, line => line.Contains("could not be written", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_that_cannot_be_written_costs_only_itself_and_is_reported()
    {
        Open("[Elevation]\n\"Scale\" = 7\n");
        var own = Path.Combine(directory, "UserData", "Own.cfg");
        var own_category = MelonPreferences.CreateCategory("Own");
        own_category.SetFilePath(own);
        own_category.CreateEntry("Kept", 1);
        MelonPreferences.CreateCategory("Elevation").CreateEntry("Scale", 1);
        // A folder where the file should be: neither Windows nor Linux (nor root, as in CI) can write it.
        File.Delete(DefaultFile);
        Directory.CreateDirectory(DefaultFile);

        MelonPreferences.Save();
        own_category.SaveToFile(false);
        MelonPreferences.CreateCategory("Elevation").SaveToFile(true);

        Assert.Contains("Kept = 1", File.ReadAllText(own), StringComparison.Ordinal);
        Assert.Contains(logs.Lines, line => line.Contains($"Preferences could not be written to {DefaultFile}", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Lines, line => line.Contains($"MelonPreferences Saved to {DefaultFile}", StringComparison.Ordinal));
    }

    [Fact]
    public void Save_logs_each_file_it_wrote()
    {
        Open();
        var own = Path.Combine(directory, "UserData", "Own.cfg");
        var own_category = MelonPreferences.CreateCategory("Own");
        own_category.SetFilePath(own);
        own_category.CreateEntry("Kept", 1);
        MelonPreferences.CreateCategory("Elevation").CreateEntry("Scale", 1);

        MelonPreferences.Save();

        Assert.Contains(logs.Lines, line => line.Contains($"MelonPreferences Saved to {DefaultFile}", StringComparison.Ordinal));
        Assert.Contains(logs.Lines, line => line.Contains($"MelonPreferences Saved to {own}", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_no_category_uses_any_more_is_not_written()
    {
        Open();
        var first = Path.Combine(directory, "UserData", "First.cfg");
        var second = Path.Combine(directory, "UserData", "Second.cfg");
        var category = MelonPreferences.CreateCategory("Moving");
        category.CreateEntry("Value", 1);

        category.SetFilePath(first);
        category.SetFilePath(second);
        MelonPreferences.Save();

        Assert.False(File.Exists(first));
        Assert.Contains("Value = 1", File.ReadAllText(second), StringComparison.Ordinal);
    }

    [Fact]
    public void A_relative_own_path_is_fixed_when_given()
    {
        Open();
        var previous = Environment.CurrentDirectory;
        var category = MelonPreferences.CreateCategory("Relative");
        category.CreateEntry("Value", 1);
        try
        {
            Environment.CurrentDirectory = directory;
            category.SetFilePath("UserData/Relative.cfg");
            Environment.CurrentDirectory = Path.GetTempPath();
            MelonPreferences.Save();
        }
        finally
        {
            Environment.CurrentDirectory = previous;
        }

        Assert.True(File.Exists(Path.Combine(directory, "UserData", "Relative.cfg")));
    }

    [Fact]
    public void SetFilePath_to_the_default_file_keeps_the_category_there()
    {
        Open("[Other]\n\"Kept\" = 1\n[Back]\n\"Value\" = 4\n");
        var category = MelonPreferences.CreateCategory("Back");
        var value = category.CreateEntry("Value", 1);
        var kept = MelonPreferences.CreateCategory("Other").CreateEntry("Kept", 0);

        category.SetFilePath(DefaultFile);
        value.Value = 5;
        kept.Value = 2;
        MelonPreferences.Save();

        var saved = File.ReadAllText(DefaultFile);
        Assert.Contains("Value = 5", saved, StringComparison.Ordinal);
        Assert.Contains("Kept = 2", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void An_old_identifier_s_value_moves_to_the_new_key()
    {
        Open("[Renamed]\n\"Old\" = 4\n");
        var entry = MelonPreferences.CreateCategory("Renamed").CreateEntry("New", 1, oldIdentifier: "Old");

        MelonPreferences.Save();

        var saved = File.ReadAllText(DefaultFile);
        Assert.Equal(4, entry.Value);
        Assert.Contains("New = 4", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("Old", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_handler_subscribed_twice_runs_once()
    {
        Open();
        var entry = MelonPreferences.CreateCategory("Weather").CreateEntry("Fog", 0);
        var calls = 0;
        LemonAction<int, int> handler = (_, _) => calls++;
        entry.OnEntryValueChanged.Subscribe(handler);
        entry.OnEntryValueChanged.Subscribe(handler);

        entry.Value = 1;

        Assert.Equal(1, calls);
    }

    [Fact]
    public void A_file_that_cannot_be_read_on_LoadFromFile_is_not_written_afterwards()
    {
        Open("[Elevation]\n\"Scale\" = 7\n");
        var category = MelonPreferences.CreateCategory("Elevation");
        category.CreateEntry("Scale", 1);
        const string Broken = "[Elevation\n";
        File.WriteAllText(DefaultFile, Broken);

        category.LoadFromFile(false);
        category.SaveToFile(false);

        Assert.Equal(Broken, File.ReadAllText(DefaultFile));
    }

    [Fact]
    public void A_file_value_of_the_wrong_type_keeps_the_default_and_says_so()
    {
        Open("[Elevation]\n\"Scale\" = \"tall\"\n");

        var scale = MelonPreferences.CreateCategory("Elevation").CreateEntry("Scale", 1);

        Assert.Equal(1, scale.Value);
        Assert.Contains(logs.Lines, line => line.Contains("Preferences Elevation.Scale: the file's value", StringComparison.Ordinal));
    }
}
