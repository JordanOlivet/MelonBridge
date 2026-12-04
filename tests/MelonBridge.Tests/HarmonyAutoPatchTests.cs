using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using MelonLoader;
using Mono.Cecil;
using Xunit;

namespace MelonBridge.Tests;

/// HarmonyX cannot run on the tests' runtime: the patching of one type is a recorder here, HarmonyX's
/// class processor in the game (checked end to end).
public class HarmonyAutoPatchTests
{
    private static MelonMod Load(byte[] bytes)
    {
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), new ListLog(), new GameIdentity("Funselektor", "over the hill"));
        return loader.Load(new[] { new ModFile("MelonBridge.TestMod.dll", bytes) }).Single();
    }

    private static byte[] Edited(Action<ModuleDefinition> edit)
    {
        using var module = ModuleDefinition.ReadModule(Modules.TestModPath, new ReaderParameters { AssemblyResolver = Modules.ResolverOverTestOutput() });
        edit(module);
        return Modules.Bytes(module);
    }

    [Fact]
    public void Every_type_of_the_mod_goes_through_its_melon_and_the_count_is_logged()
    {
        SectionLogs.Connect();
        var melon = Load(File.ReadAllBytes(Modules.TestModPath));
        var log = new ListLog();
        var patched = new List<string>();

        new HarmonyAutoPatch((owner, type) =>
        {
            patched.Add($"{owner.Info.Name}: {type.Name}");
            return type.Name == "TestMod" ? 2 : 0;
        }, log).Apply(new[] { melon });

        Assert.Contains("Test Mod: TestMod", patched);
        Assert.Equal(melon.GetType().Assembly.GetTypes().Length, patched.Count);
        Assert.Contains("info: Test Mod: Harmony patched 2 method(s)", log.Lines);
    }

    [Fact]
    public void An_assembly_with_HarmonyDontPatchAll_is_left_alone()
    {
        SectionLogs.Connect();
        var melon = Load(Edited(module =>
        {
            var attribute = module.ImportReference(typeof(HarmonyDontPatchAllAttribute).GetConstructor(Type.EmptyTypes));
            module.Assembly.CustomAttributes.Add(new CustomAttribute(attribute));
        }));
        var patched = 0;

        var log = new ListLog();

        new HarmonyAutoPatch((_, _) => ++patched, log).Apply(new[] { melon });

        Assert.Equal(0, patched);
        Assert.Contains("info: Test Mod: not patched automatically ([HarmonyDontPatchAll])", log.Lines);
    }

    [Fact]
    public void A_type_that_fails_is_reported_through_the_melon_s_logger_and_the_others_still_go()
    {
        var logs = SectionLogs.Connect();
        var melon = Load(File.ReadAllBytes(Modules.TestModPath));
        var patched = new List<string>();

        new HarmonyAutoPatch((_, type) =>
        {
            if (type.Name == "TestMod")
                throw new InvalidOperationException("planted patch failure");
            patched.Add(type.Name);
            return 0;
        }, new ListLog()).Apply(new[] { melon });

        Assert.Equal(melon.GetType().Assembly.GetTypes().Length - 1, patched.Count);
        Assert.Contains(logs.Lines, line => line.StartsWith("Test_Mod: error: Failed to HarmonyInit PatchAll: MelonBridge.TestMod.TestMod", StringComparison.Ordinal));
    }

    [Fact]
    public void Types_that_do_not_load_are_skipped_with_a_warning()
    {
        SectionLogs.Connect();
        var melon = Load(Edited(module =>
        {
            var gone = new AssemblyNameReference("GoneAssembly", new Version(1, 0, 0, 0));
            module.AssemblyReferences.Add(gone);
            module.Types.Add(new TypeDefinition("MelonBridge.TestMod", "Orphan", TypeAttributes.Public | TypeAttributes.Class, new TypeReference("Gone", "Base", module, gone)));
        }));
        var log = new ListLog();
        var patched = new List<string>();

        new HarmonyAutoPatch((_, type) =>
        {
            patched.Add(type.Name);
            return 0;
        }, log).Apply(new[] { melon });

        Assert.Contains("TestMod", patched);
        Assert.DoesNotContain("Orphan", patched);
        Assert.Contains(log.Lines, line => line.StartsWith("warning: MelonBridge.TestMod: some types do not load and are not patched", StringComparison.Ordinal));
    }

    [Fact]
    public void Each_melon_is_patched_on_its_own_and_gets_its_line_even_at_zero()
    {
        var logs = SectionLogs.Connect();
        var bytes = File.ReadAllBytes(Modules.TestModPath);
        var failing = Load(bytes);
        var other = Load(Edited(module => module.Assembly.Name.Name = "OtherMod"));
        var log = new ListLog();
        var patchedFor = new List<MelonMod>();

        new HarmonyAutoPatch((owner, _) =>
        {
            if (owner == failing)
                throw new InvalidOperationException("planted patch failure");
            patchedFor.Add(owner);
            return 0;
        }, log).Apply(new[] { failing, other });

        Assert.All(patchedFor, owner => Assert.Same(other, owner));
        Assert.NotEmpty(patchedFor);
        Assert.Equal(2, log.Lines.Count(line => line == "info: Test Mod: Harmony patched 0 method(s)"));
    }

    [Fact]
    public void The_Harmony_id_is_MelonLoader_s()
    {
        SectionLogs.Connect();
        var melon = Load(File.ReadAllBytes(Modules.TestModPath));

        Assert.Equal($"{melon.GetType().Assembly.FullName}:Test Mod", melon.HarmonyId);
    }
}
