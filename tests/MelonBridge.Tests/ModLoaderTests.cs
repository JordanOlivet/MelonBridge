using System;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using MelonLoader;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;

namespace MelonBridge.Tests;

/// Integration: the loader loads a mod built against the bridge's MelonLoader API, from its bytes.
public class ModLoaderTests
{
    private static readonly GameIdentity OverTheHill = new("Funselektor", "over the hill");

    private static (MelonMod? Melon, ListLog Log) Load(byte[] bytes, GameIdentity game)
    {
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, game);
        return (loader.Load(new[] { new ModFile("MelonBridge.TestMod.dll", bytes) }).SingleOrDefault(), log);
    }

    private static byte[] TestModBytes() => File.ReadAllBytes(Modules.TestModPath);

    private static byte[] Edited(Action<ModuleDefinition> edit)
    {
        using var module = ModuleDefinition.ReadModule(Modules.TestModPath, new ReaderParameters { AssemblyResolver = Modules.ResolverOverTestOutput() });
        edit(module);
        return Modules.Bytes(module);
    }

    [Fact]
    public void A_mod_for_this_game_is_created_registered_and_given_its_info()
    {
        var (melon, log) = Load(TestModBytes(), OverTheHill);

        Assert.NotNull(melon);
        Assert.Equal("MelonBridge.TestMod.TestMod", melon!.GetType().FullName);
        Assert.Equal(("Test Mod", "1.2.3", "MelonBridge"), (melon.Info.Name, melon.Info.Version, melon.Info.Author));
        Assert.Contains(melon, MelonMod.RegisteredMelons);
        Assert.Contains(log.Lines, line => line == "info: MelonBridge.TestMod.dll: Test Mod 1.2.3 by MelonBridge loaded");
    }

    [Fact]
    public void A_mod_for_another_game_is_skipped()
    {
        var (melon, log) = Load(TestModBytes(), new GameIdentity("Someone", "another game"));

        Assert.Null(melon);
        Assert.Contains(log.Lines, line => line.StartsWith("warning: MelonBridge.TestMod.dll: Test Mod is written for Funselektor/over the hill, not Someone/another game", StringComparison.Ordinal));
    }

    [Fact]
    public void A_mod_that_calls_a_MelonLoader_member_the_bridge_lacks_is_not_loaded_and_the_member_is_named()
    {
        var bytes = Edited(module =>
        {
            var melonLoader = module.AssemblyReferences.Single(reference => reference.Name == "MelonLoader");
            var msg = new MethodReference("Msg", module.TypeSystem.Void, new TypeReference("MelonLoader", "NotInTheBridge", module, melonLoader));
            msg.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
            var initialize = module.Types.Single(type => type.Name == "TestMod").Methods.Single(method => method.Name == "OnInitializeMelon");
            var il = initialize.Body.GetILProcessor();
            il.InsertBefore(initialize.Body.Instructions[0], il.Create(OpCodes.Call, msg));
            il.InsertBefore(initialize.Body.Instructions[0], il.Create(OpCodes.Ldnull));
        });

        var (melon, log) = Load(bytes, OverTheHill);

        Assert.Null(melon);
        Assert.Contains(log.Lines, line => line.StartsWith("error: MelonBridge.TestMod.dll: not loaded, MelonBridge lacks 2 MelonLoader member(s): [MelonLoader] MelonLoader.NotInTheBridge", StringComparison.Ordinal)
            && line.Contains("MelonLoader.NotInTheBridge::Msg(System.String)", StringComparison.Ordinal));
    }

    [Fact]
    public void A_mod_that_fails_while_loading_does_not_stop_the_next_one()
    {
        // MelonInfo names a melon type that does not exist: reading the attribute throws once the assembly is loaded.
        var broken = Edited(module =>
        {
            var info = module.Assembly.CustomAttributes.Single(attribute => attribute.AttributeType.Name == nameof(MelonInfoAttribute));
            var argument = info.ConstructorArguments[0];
            info.ConstructorArguments[0] = new CustomAttributeArgument(argument.Type, new TypeReference("Nowhere", "Missing", module, module.TypeSystem.CoreLibrary));
            module.Assembly.Name.Name = "BrokenMod";
        });
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, OverTheHill);

        var melons = loader.Load(new[] { new ModFile("Broken.dll", broken), new ModFile("MelonBridge.TestMod.dll", TestModBytes()) });

        Assert.Single(melons);
        Assert.Contains(log.Lines, line => line.StartsWith("error: Broken.dll: loading failed, skipped:", StringComparison.Ordinal));
    }

    [Fact]
    public void A_mod_missing_a_game_member_loads_with_a_warning_that_names_it()
    {
        var bytes = Edited(module =>
        {
            var removed = new MethodReference("RemovedByAnUpdate", module.TypeSystem.Void, module.TypeSystem.String);
            var update = module.Types.Single(type => type.Name == "TestMod").Methods.Single(method => method.Name == "OnLateInitializeMelon");
            var il = update.Body.GetILProcessor();
            il.InsertBefore(update.Body.Instructions[0], il.Create(OpCodes.Call, removed));
        });

        var (melon, log) = Load(bytes, OverTheHill);

        Assert.NotNull(melon);
        Assert.Contains(log.Lines, line => line.StartsWith("warning: MelonBridge.TestMod.dll: 1 reference(s) missing outside MelonLoader", StringComparison.Ordinal)
            && line.Contains("System.String::RemovedByAnUpdate()", StringComparison.Ordinal));
    }

    [Fact]
    public void A_second_melon_with_the_same_name_and_author_is_skipped_as_MelonLoader_does()
    {
        var log = new ListLog();
        var loader = new ModLoader(new FakeCatalog(), Modules.ResolverOverTestOutput(), log, OverTheHill);

        var melons = loader.Load(new[] { new ModFile("First.dll", TestModBytes()), new ModFile("Second.dll", TestModBytes()) });

        Assert.Single(melons);
        Assert.Contains("warning: Second.dll: Test Mod by MelonBridge is already loaded from First.dll: skipped", log.Lines);
    }

    [Fact]
    public void A_file_that_is_not_a_melon_is_skipped()
    {
        var bytes = Edited(module =>
        {
            var info = module.Assembly.CustomAttributes.Single(attribute => attribute.AttributeType.Name == nameof(MelonInfoAttribute));
            module.Assembly.CustomAttributes.Remove(info);
        });

        var (melon, log) = Load(bytes, OverTheHill);

        Assert.Null(melon);
        Assert.Contains("info: MelonBridge.TestMod.dll: no MelonInfo attribute, not a melon, skipped", log.Lines);
    }

    [Fact]
    public void A_file_that_is_not_an_assembly_is_skipped()
    {
        var (melon, log) = Load(new byte[] { 1, 2, 3 }, OverTheHill);

        Assert.Null(melon);
        Assert.Contains(log.Lines, line => line.StartsWith("warning: MelonBridge.TestMod.dll: not a .NET assembly, skipped", StringComparison.Ordinal));
    }
}
