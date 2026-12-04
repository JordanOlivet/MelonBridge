using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

namespace MelonBridge.Core;

/// Resolves every type and member a mod references, so what is missing is named before the mod runs (ADR-001).
public static class ReferenceChecker
{
    public static IReadOnlyList<MissingReference> FindMissing(ModuleDefinition module)
    {
        var missing = new List<MissingReference>();
        foreach (var type in module.GetTypeReferences())
        {
            if (!Resolves(type.Resolve))
                missing.Add(new MissingReference(AssemblyOf(type), type.FullName));
        }
        foreach (var member in module.GetMemberReferences())
        {
            // A multi-dimensional array's Get, Set, Address and constructor are provided by the runtime.
            if (member.DeclaringType is ArrayType)
                continue;
            if (!Resolves(member.Resolve))
                missing.Add(new MissingReference(AssemblyOf(member.DeclaringType), member.FullName));
        }
        return missing.Distinct().ToList();
    }

    private static bool Resolves(Func<IMemberDefinition?> resolve)
    {
        try
        {
            return resolve() != null;
        }
        catch (AssemblyResolutionException)
        {
            // The assembly itself is missing: the reference is reported with it.
            return false;
        }
    }

    private static string AssemblyOf(TypeReference type)
    {
        var element = type.GetElementType();
        while (element.DeclaringType != null)
            element = element.DeclaringType;
        return element.Scope switch
        {
            AssemblyNameReference assembly => assembly.Name,
            ModuleDefinition module => module.Assembly.Name.Name,
            var scope => scope.Name,
        };
    }
}

public readonly record struct MissingReference(string Assembly, string Name);
