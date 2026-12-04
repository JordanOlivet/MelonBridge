using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonBridge.Core;
using Mono.Cecil;
using Xunit;

// The API's registration lists are static: tests that load melons must not run at the same time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace MelonBridge.Tests;

internal sealed class FakeCatalog : IInteropCatalog
{
    private readonly Dictionary<string, HashSet<string>> types = new();

    public FakeCatalog With(string assembly, params string[] fullNames)
    {
        if (!types.TryGetValue(assembly, out var names))
            types[assembly] = names = new HashSet<string>();
        names.UnionWith(fullNames);
        return this;
    }

    public bool HasAssembly(string assemblyName) => types.ContainsKey(assemblyName);

    public bool HasType(string assemblyName, string fullName) => types.TryGetValue(assemblyName, out var names) && names.Contains(fullName);
}

internal sealed class ListLog : ILoaderLog
{
    public List<string> Lines { get; } = new();

    public void LogInfo(string message) => Lines.Add("info: " + message);

    public void LogWarning(string message) => Lines.Add("warning: " + message);

    public void LogError(string message) => Lines.Add("error: " + message);
}

/// MelonLoader's logger connected to lists: one line per call, "section: level: text".
internal sealed class SectionLogs
{
    private SectionLogs()
    {
    }

    public List<string> Lines { get; } = new();

    public static SectionLogs Connect()
    {
        var logs = new SectionLogs();
        MelonLogging.Connect(section => new Source(logs.Lines, section));
        return logs;
    }

    private sealed class Source : ILoaderLog
    {
        private readonly List<string> lines;
        private readonly string section;

        public Source(List<string> lines, string section)
        {
            this.lines = lines;
            this.section = section;
        }

        public void LogInfo(string message) => lines.Add($"{section}: info: {message}");

        public void LogWarning(string message) => lines.Add($"{section}: warning: {message}");

        public void LogError(string message) => lines.Add($"{section}: error: {message}");
    }
}

internal static class Modules
{
    /// Writes a module built in memory and reads it back, so its references come from metadata as a mod's do.
    public static ModuleDefinition RoundTrip(ModuleDefinition module, IAssemblyResolver? resolver = null)
    {
        var bytes = Bytes(module);
        return ModuleDefinition.ReadModule(new MemoryStream(bytes), new ReaderParameters { AssemblyResolver = resolver ?? new DefaultAssemblyResolver() });
    }

    public static byte[] Bytes(ModuleDefinition module)
    {
        using var stream = new MemoryStream();
        module.Write(stream);
        return stream.ToArray();
    }

    public static string TypeNameOf(ModuleDefinition module, string fieldName)
    {
        var field = module.Types.SelectMany(type => type.Fields).Single(f => f.Name == fieldName);
        var type = field.FieldType;
        var scope = type;
        while (scope.DeclaringType != null)
            scope = scope.DeclaringType;
        return $"[{scope.Scope.Name}] {type.FullName}";
    }

    public static string TestModPath => Path.Combine(AppContext.BaseDirectory, "MelonBridge.TestMod.dll");

    public static DefaultAssemblyResolver ResolverOverTestOutput()
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(AppContext.BaseDirectory);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location)!);
        return resolver;
    }
}
