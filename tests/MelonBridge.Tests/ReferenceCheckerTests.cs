using System;
using System.Linq;
using MelonBridge.Core;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;

namespace MelonBridge.Tests;

public class ReferenceCheckerTests
{
    [Fact]
    public void Existing_references_resolve_and_missing_ones_are_named_with_their_assembly()
    {
        var mod = ModuleDefinition.CreateModule("Mod", new ModuleParameters { Kind = ModuleKind.Dll, AssemblyResolver = Modules.ResolverOverTestOutput() });
        var holder = new TypeDefinition("ModNamespace", "Holder", TypeAttributes.Public | TypeAttributes.Class, mod.TypeSystem.Object);
        mod.Types.Add(holder);
        var method = new MethodDefinition("Run", MethodAttributes.Public | MethodAttributes.Static, mod.TypeSystem.Void);
        holder.Methods.Add(method);
        var il = method.Body.GetILProcessor();
        // string.IsNullOrEmpty exists; MelonLoader.MelonLogger.Msg(string) does not exist in the bridge's API yet.
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Call, mod.ImportReference(typeof(string).GetMethod(nameof(string.IsNullOrEmpty))));
        il.Emit(OpCodes.Pop);
        var melonLoader = new AssemblyNameReference("MelonLoader", new Version(0, 7, 3, 0));
        mod.AssemblyReferences.Add(melonLoader);
        var logger = new TypeReference("MelonLoader", "MelonLogger", mod, melonLoader);
        var msg = new MethodReference("Msg", mod.TypeSystem.Void, logger);
        msg.Parameters.Add(new ParameterDefinition(mod.TypeSystem.String));
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Call, msg);
        il.Emit(OpCodes.Ret);

        var missing = ReferenceChecker.FindMissing(Modules.RoundTrip(mod, Modules.ResolverOverTestOutput()));

        Assert.Equal(
            new[] { new MissingReference("MelonLoader", "MelonLoader.MelonLogger"), new MissingReference("MelonLoader", "System.Void MelonLoader.MelonLogger::Msg(System.String)") },
            missing.OrderBy(reference => reference.Name, StringComparer.Ordinal));
    }
}
