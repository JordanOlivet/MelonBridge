using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace MelonBridge.Core;

/// BepInEx's interop folder. An assembly's type names are read the first time a mod asks for them:
/// the mods reference a few tens of the folder's two hundred assemblies.
public sealed class InteropDirectoryCatalog : IInteropCatalog
{
    private readonly string directory;
    private readonly HashSet<string> assemblies;
    private readonly Dictionary<string, HashSet<string>> types = new(StringComparer.Ordinal);

    public InteropDirectoryCatalog(string directory)
    {
        this.directory = directory;
        assemblies = new HashSet<string>(Directory.GetFiles(directory, "*.dll").Select(path => Path.GetFileNameWithoutExtension(path)), StringComparer.Ordinal);
    }

    public bool HasAssembly(string assemblyName) => assemblies.Contains(assemblyName);

    public bool HasType(string assemblyName, string fullName) => HasAssembly(assemblyName) && TypesOf(assemblyName).Contains(fullName);

    private HashSet<string> TypesOf(string assemblyName)
    {
        if (!types.TryGetValue(assemblyName, out var names))
        {
            using var module = ModuleDefinition.ReadModule(Path.Combine(directory, assemblyName + ".dll"));
            names = new HashSet<string>(module.Types.Select(type => type.FullName), StringComparer.Ordinal);
            types[assemblyName] = names;
        }
        return names;
    }
}
