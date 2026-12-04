using System;
using System.IO;
using MelonBridge.Core;
using Mono.Cecil;
using Xunit;

namespace MelonBridge.Tests;

public sealed class InteropDirectoryCatalogTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("melonbridge-interop-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void Assemblies_are_the_folder_s_files_and_types_their_top_level_definitions()
    {
        var module = ModuleDefinition.CreateModule("FMODUnity", new ModuleParameters { Kind = ModuleKind.Dll });
        module.Types.Add(new TypeDefinition("FMODUnity", "RuntimeManager", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object));
        module.Types.Add(new TypeDefinition("", "GlobalType", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object));
        module.Write(Path.Combine(directory, "FMODUnity.dll"));

        var catalog = new InteropDirectoryCatalog(directory);

        Assert.True(catalog.HasAssembly("FMODUnity"));
        Assert.False(catalog.HasAssembly("Il2CppFMODUnity"));
        Assert.True(catalog.HasType("FMODUnity", "FMODUnity.RuntimeManager"));
        Assert.True(catalog.HasType("FMODUnity", "GlobalType"));
        Assert.False(catalog.HasType("FMODUnity", "Il2CppFMODUnity.RuntimeManager"));
        Assert.False(catalog.HasType("Missing", "FMODUnity.RuntimeManager"));
    }
}
