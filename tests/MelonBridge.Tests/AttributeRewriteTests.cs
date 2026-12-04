using System;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;

namespace MelonBridge.Tests;

/// The attribute arguments the main rewriter test does not hold: generic instances, named arguments of an
/// interop enum type, and attributes Cecil cannot parse.
public sealed class AttributeRewriteTests : IDisposable
{
    private static readonly FakeCatalog Catalog = new FakeCatalog()
        .With("FMODUnity", "FMODUnity.RuntimeManager")
        .With("Assembly-CSharp", "GameMode");

    private readonly string directory = Directory.CreateTempSubdirectory("melonbridge-attributes-").FullName;
    private readonly System.Collections.Generic.List<DefaultAssemblyResolver> resolvers = new();

    public void Dispose()
    {
        // The resolvers keep the assemblies they read open.
        resolvers.ForEach(resolver => resolver.Dispose());
        Directory.Delete(directory, recursive: true);
    }

    private DefaultAssemblyResolver Resolver()
    {
        var resolver = Modules.ResolverOverTestOutput();
        resolver.AddSearchDirectory(directory);
        resolvers.Add(resolver);
        return resolver;
    }

    /// An Assembly-CSharp on disk with the enum under both names, so Cecil can write the mod before and after the rewrite.
    private void WriteGameAssembly()
    {
        var game = ModuleDefinition.CreateModule("Assembly-CSharp", new ModuleParameters { Kind = ModuleKind.Dll, AssemblyResolver = Resolver() });
        foreach (var ns in new[] { "Il2Cpp", "" })
        {
            var mode = new TypeDefinition(ns, "GameMode", TypeAttributes.Public | TypeAttributes.Sealed, game.ImportReference(typeof(Enum)));
            mode.Fields.Add(new FieldDefinition("value__", FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName, game.TypeSystem.Int32));
            game.Types.Add(mode);
        }
        game.Write(Path.Combine(directory, "Assembly-CSharp.dll"));
    }

    private static MethodDefinition AddAttributeType(ModuleDefinition mod, string name, params TypeReference[] parameters)
    {
        var attribute = new TypeDefinition("ModNamespace", name, TypeAttributes.Public | TypeAttributes.Class, mod.ImportReference(typeof(Attribute)));
        var constructor = new MethodDefinition(".ctor", MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, mod.TypeSystem.Void);
        foreach (var parameter in parameters)
            constructor.Parameters.Add(new ParameterDefinition(parameter));
        constructor.Body.GetILProcessor().Emit(OpCodes.Ret);
        attribute.Methods.Add(constructor);
        mod.Types.Add(attribute);
        return constructor;
    }

    [Fact]
    public void Generic_arguments_and_named_enum_arguments_are_rewritten()
    {
        WriteGameAssembly();
        var mod = ModuleDefinition.CreateModule("Mod", new ModuleParameters { Kind = ModuleKind.Dll, AssemblyResolver = Resolver() });
        var fmod = new AssemblyNameReference("Il2CppFMODUnity", new Version(0, 0, 0, 0));
        var game = new AssemblyNameReference("Assembly-CSharp", new Version(0, 0, 0, 0));
        mod.AssemblyReferences.Add(fmod);
        mod.AssemblyReferences.Add(game);
        var typeType = mod.ImportReference(typeof(Type));
        var constructor = AddAttributeType(mod, "MarkerAttribute", typeType);
        var mode = new TypeReference("Il2Cpp", "GameMode", mod, game, valueType: true);
        constructor.DeclaringType.Fields.Add(new FieldDefinition("Mode", FieldAttributes.Public, mode));
        // [Marker(typeof(List<Il2CppFMODUnity.RuntimeManager>), Mode = (Il2Cpp.GameMode)1)]
        var list = new GenericInstanceType(mod.ImportReference(typeof(System.Collections.Generic.List<>)));
        list.GenericArguments.Add(new TypeReference("Il2CppFMODUnity", "RuntimeManager", mod, fmod));
        var attribute = new CustomAttribute(constructor);
        attribute.ConstructorArguments.Add(new CustomAttributeArgument(typeType, list));
        attribute.Fields.Add(new Mono.Cecil.CustomAttributeNamedArgument("Mode", new CustomAttributeArgument(mode, 1)));
        constructor.DeclaringType.CustomAttributes.Add(attribute);

        var read = Modules.RoundTrip(mod, Resolver());
        var counts = new InteropNameRewriter(Catalog).Rewrite(read);
        var rewritten = Modules.RoundTrip(read, Resolver()).Types.Single(type => type.Name == "MarkerAttribute").CustomAttributes.Single();

        var generic = (GenericInstanceType)rewritten.ConstructorArguments.Single().Value;
        var argument = generic.GenericArguments.Single();
        Assert.Equal("[FMODUnity] FMODUnity.RuntimeManager", $"[{argument.Scope.Name}] {argument.FullName}");
        Assert.Equal("GameMode", rewritten.Fields.Single().Argument.Type.FullName);
        Assert.Equal(1, counts.AssemblyReferences);
    }

    [Fact]
    public void An_attribute_Cecil_cannot_parse_is_reported()
    {
        var mod = ModuleDefinition.CreateModule("Mod", new ModuleParameters { Kind = ModuleKind.Dll, AssemblyResolver = Resolver() });
        var gone = new AssemblyNameReference("Il2CppGone", new Version(0, 0, 0, 0));
        mod.AssemblyReferences.Add(gone);
        // An enum parameter from an assembly nobody has: its size is unknown, so the blob cannot be read.
        var constructor = AddAttributeType(mod, "EnumMarkerAttribute", new TypeReference("Il2CppGone", "Mode", mod, gone, valueType: true));
        constructor.DeclaringType.CustomAttributes.Add(new CustomAttribute(constructor, new byte[] { 1, 0, 5, 0, 0, 0, 0, 0 }));

        var counts = new InteropNameRewriter(Catalog).Rewrite(Modules.RoundTrip(mod, Resolver()));

        Assert.Equal(new[] { "ModNamespace.EnumMarkerAttribute on ModNamespace.EnumMarkerAttribute" }, counts.UnparsedAttributes);
    }
}
