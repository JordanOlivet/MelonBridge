using System;
using System.Linq;
using MelonBridge.Core;
using Mono.Cecil;
using Xunit;

namespace MelonBridge.Tests;

public class InteropNameRewriterTests
{
    // BepInEx's interop as these tests see it: unprefixed third-party assemblies and global game types,
    // with the prefixed names that exist on both sides.
    private static readonly FakeCatalog Catalog = new FakeCatalog()
        .With("FMODUnity", "FMODUnity.RuntimeManager")
        .With("Assembly-CSharp", "CarController", "Il2CppMicrosoft.CodeAnalysis.EmbeddedAttribute", "Microsoft.CodeAnalysis.EmbeddedAttribute", "Garage")
        .With("Il2Cppmscorlib", "Il2CppSystem.Object")
        // Unprefixed twins of names that exist prefixed: the prefixed name, which BepInEx has, wins.
        .With("mscorlib", "System.Object");

    private static ModuleDefinition RewrittenMod(out RewriteCounts counts)
    {
        var mod = ModuleDefinition.CreateModule("Mod", new ModuleParameters { Kind = ModuleKind.Dll });
        var fmod = new AssemblyNameReference("Il2CppFMODUnity", new Version(0, 0, 0, 0));
        var game = new AssemblyNameReference("Assembly-CSharp", new Version(0, 0, 0, 0));
        var corlib = new AssemblyNameReference("Il2Cppmscorlib", new Version(4, 0, 0, 0));
        var other = new AssemblyNameReference("Il2CppNotInterop", new Version(0, 0, 0, 0));
        foreach (var reference in new[] { fmod, game, corlib, other })
            mod.AssemblyReferences.Add(reference);
        var holder = new TypeDefinition("ModNamespace", "Holder", TypeAttributes.Public | TypeAttributes.Class, mod.TypeSystem.Object);
        mod.Types.Add(holder);
        void Field(string name, TypeReference type) => holder.Fields.Add(new FieldDefinition(name, FieldAttributes.Public | FieldAttributes.Static, type));
        Field("prefixedAssembly", new TypeReference("Il2CppFMODUnity", "RuntimeManager", mod, fmod));
        Field("globalGameType", new TypeReference("Il2Cpp", "CarController", mod, game));
        Field("sameOnBothSides", new TypeReference("Il2CppSystem", "Object", mod, corlib));
        Field("prefixedNamespaceOnBothSides", new TypeReference("Il2CppMicrosoft.CodeAnalysis", "EmbeddedAttribute", mod, game));
        Field("unknownToInterop", new TypeReference("Il2CppNotInterop", "Thing", mod, other));
        Field("missingFromGame", new TypeReference("Il2Cpp", "RemovedByAnUpdate", mod, game));
        var outer = new TypeReference("Il2Cpp", "Garage", mod, game);
        Field("nested", new TypeReference("", "Slot", mod, game) { DeclaringType = outer });

        // [Marker(typeof(Il2CppFMODUnity.RuntimeManager))]: the type argument is stored as a name.
        var marker = new TypeDefinition("ModNamespace", "MarkerAttribute", TypeAttributes.Public | TypeAttributes.Class, mod.ImportReference(typeof(Attribute)));
        var constructor = new MethodDefinition(".ctor", MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, mod.TypeSystem.Void);
        var typeType = mod.ImportReference(typeof(Type));
        constructor.Parameters.Add(new ParameterDefinition(typeType));
        constructor.Body.GetILProcessor().Emit(Mono.Cecil.Cil.OpCodes.Ret);
        marker.Methods.Add(constructor);
        mod.Types.Add(marker);
        var attribute = new CustomAttribute(constructor);
        attribute.ConstructorArguments.Add(new CustomAttributeArgument(typeType, new TypeReference("Il2CppFMODUnity", "RuntimeManager", mod, fmod)));
        holder.CustomAttributes.Add(attribute);

        var read = Modules.RoundTrip(mod);
        counts = new InteropNameRewriter(Catalog).Rewrite(read);
        return Modules.RoundTrip(read);
    }

    [Fact]
    public void A_prefixed_third_party_assembly_and_namespace_lose_the_prefix()
    {
        Assert.Equal("[FMODUnity] FMODUnity.RuntimeManager", Modules.TypeNameOf(RewrittenMod(out _), "prefixedAssembly"));
    }

    [Fact]
    public void A_global_game_type_loses_the_Il2Cpp_namespace()
    {
        Assert.Equal("[Assembly-CSharp] CarController", Modules.TypeNameOf(RewrittenMod(out _), "globalGameType"));
    }

    [Fact]
    public void Names_BepInEx_also_has_are_kept()
    {
        var mod = RewrittenMod(out _);
        Assert.Equal("[Il2Cppmscorlib] Il2CppSystem.Object", Modules.TypeNameOf(mod, "sameOnBothSides"));
        Assert.Equal("[Assembly-CSharp] Il2CppMicrosoft.CodeAnalysis.EmbeddedAttribute", Modules.TypeNameOf(mod, "prefixedNamespaceOnBothSides"));
    }

    [Fact]
    public void Names_with_no_match_are_left_for_the_check_to_report()
    {
        var mod = RewrittenMod(out _);
        Assert.Equal("[Il2CppNotInterop] Il2CppNotInterop.Thing", Modules.TypeNameOf(mod, "unknownToInterop"));
        Assert.Equal("[Assembly-CSharp] Il2Cpp.RemovedByAnUpdate", Modules.TypeNameOf(mod, "missingFromGame"));
    }

    [Fact]
    public void A_nested_type_follows_its_outermost_type()
    {
        Assert.Equal("[Assembly-CSharp] Garage/Slot", Modules.TypeNameOf(RewrittenMod(out _), "nested"));
    }

    [Fact]
    public void An_attribute_type_argument_is_rewritten_with_its_assembly()
    {
        var mod = RewrittenMod(out _);
        var argument = mod.Types.Single(type => type.Name == "Holder").CustomAttributes.Single().ConstructorArguments.Single();
        var type = (TypeReference)argument.Value;
        Assert.Equal("[FMODUnity] FMODUnity.RuntimeManager", $"[{type.Scope.Name}] {type.FullName}");
    }

    [Fact]
    public void The_counts_say_what_changed()
    {
        RewrittenMod(out var counts);
        // Assemblies: Il2CppFMODUnity. Types: RuntimeManager, CarController, Garage. Attribute types: one.
        Assert.Equal((1, 3, 1, 0), (counts.AssemblyReferences, counts.TypeReferences, counts.AttributeTypes, counts.UnparsedAttributes.Count));
    }

    [Theory]
    [InlineData("Il2Cpp", "")]
    [InlineData("Il2Cpp.Sub", "Sub")]
    [InlineData("Il2CppFMOD.Studio", "FMOD.Studio")]
    [InlineData("UnityEngine", null)]
    public void StripNamespace_takes_the_prefix_off(string ns, string? expected)
    {
        Assert.Equal(expected, InteropNameRewriter.StripNamespace(ns));
    }
}
