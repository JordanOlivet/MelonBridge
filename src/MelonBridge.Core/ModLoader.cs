using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using MelonLoader;
using Mono.Cecil;

namespace MelonBridge.Core;

/// A mod file: its name, for the log, and its bytes.
public readonly record struct ModFile(string Name, byte[] Bytes);

/// The game the mods run in, as MelonGame compares it: Unity's company and product names.
public readonly record struct GameIdentity(string Developer, string Name);

/// Turns mod files into registered melons: rewrite (ADR-005), check, load, filter by game, create.
public sealed class ModLoader
{
    private const string MelonLoaderAssembly = "MelonLoader";

    private readonly InteropNameRewriter rewriter;
    private readonly IAssemblyResolver resolver;
    private readonly ILoaderLog log;
    private readonly GameIdentity game;

    public ModLoader(IInteropCatalog catalog, IAssemblyResolver resolver, ILoaderLog log, GameIdentity game)
    {
        rewriter = new InteropNameRewriter(catalog);
        this.resolver = resolver;
        this.log = log;
        this.game = game;
    }

    /// The melons created, in the order of the files.
    public IReadOnlyList<MelonMod> Load(IEnumerable<ModFile> files)
    {
        var melons = new List<MelonMod>();
        var loadedFrom = new Dictionary<(string Name, string Author), string>();
        foreach (var file in files)
        {
            MelonMod? melon;
            try
            {
                melon = LoadOne(file);
            }
            catch (Exception error)
            {
                // A mod's metadata and types may fail in many ways (an attribute naming a type the game lost,
                // an assembly that does not load); one mod's failure must not stop the others.
                log.LogError($"{file.Name}: loading failed, skipped: {error}");
                continue;
            }
            if (melon == null)
                continue;
            // MelonLoader refuses a second melon with the same name and author.
            var identity = (melon.Info.Name, melon.Info.Author);
            if (loadedFrom.TryGetValue(identity, out var first))
            {
                log.LogWarning($"{file.Name}: {melon.Info.Name} by {melon.Info.Author} is already loaded from {first}: skipped");
                continue;
            }
            loadedFrom[identity] = file.Name;
            melon.Register();
            log.LogInfo($"{file.Name}: {melon.Info.Name} {melon.Info.Version} by {melon.Info.Author} loaded");
            melons.Add(melon);
        }
        log.LogInfo($"{melons.Count} mod(s) loaded");
        return melons;
    }

    private MelonMod? LoadOne(ModFile file)
    {
        var stopwatch = Stopwatch.StartNew();
        ModuleDefinition module;
        try
        {
            module = ModuleDefinition.ReadModule(new MemoryStream(file.Bytes), new ReaderParameters { AssemblyResolver = resolver });
        }
        catch (BadImageFormatException error)
        {
            log.LogWarning($"{file.Name}: not a .NET assembly, skipped ({error.Message})");
            return null;
        }
        using (module)
        {
            if (!module.Assembly.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == typeof(MelonInfoAttribute).FullName))
            {
                log.LogInfo($"{file.Name}: no MelonInfo attribute, not a melon, skipped");
                return null;
            }
            var counts = rewriter.Rewrite(module);
            if (counts.UnparsedAttributes.Count > 0)
                log.LogWarning($"{file.Name}: {counts.UnparsedAttributes.Count} attribute(s) could not be read, the type names they hold are not rewritten: {string.Join("; ", counts.UnparsedAttributes)}");
            if (!PassesCheck(file.Name, module))
                return null;
            using var output = new MemoryStream();
            module.Write(output);
            log.LogInfo($"{file.Name}: rewrote {counts.AssemblyReferences} assembly, {counts.TypeReferences} type and {counts.AttributeTypes} attribute type reference(s) in {stopwatch.ElapsedMilliseconds} ms");
            return Create(file.Name, Assembly.Load(output.ToArray()));
        }
    }

    /// A missing MelonLoader member is the bridge's gap: the mod would fail, so it is not loaded.
    /// A missing game member is the mod's age (built for an older game): it loads, as under MelonLoader.
    private bool PassesCheck(string fileName, ModuleDefinition module)
    {
        var missing = ReferenceChecker.FindMissing(module);
        var api = missing.Where(reference => reference.Assembly == MelonLoaderAssembly).ToList();
        var others = missing.Except(api).ToList();
        if (others.Count > 0)
            log.LogWarning($"{fileName}: {others.Count} reference(s) missing outside MelonLoader, the mod may fail where it uses them: {Describe(others)}");
        if (api.Count == 0)
            return true;
        log.LogError($"{fileName}: not loaded, MelonBridge lacks {api.Count} MelonLoader member(s): {Describe(api)}");
        return false;
    }

    private MelonMod? Create(string fileName, Assembly assembly)
    {
        var info = assembly.GetCustomAttribute<MelonInfoAttribute>()!;
        var games = assembly.GetCustomAttributes<MelonGameAttribute>().ToList();
        if (games.Count > 0 && !games.Any(attribute => attribute.IsCompatible(game.Developer, game.Name)))
        {
            log.LogWarning($"{fileName}: {info.Name} is written for {string.Join(", ", games.Select(attribute => $"{attribute.Developer}/{attribute.Name}"))}, not {game.Developer}/{game.Name}: skipped");
            return null;
        }
        if (!typeof(MelonMod).IsAssignableFrom(info.SystemType) || info.SystemType.IsAbstract)
        {
            log.LogError($"{fileName}: {info.SystemType.FullName} is not a MelonMod MelonBridge can create: skipped");
            return null;
        }
        MelonMod melon;
        try
        {
            melon = (MelonMod)Activator.CreateInstance(info.SystemType)!;
        }
        catch (Exception error) when (error is TargetInvocationException or MissingMethodException or TypeLoadException)
        {
            log.LogError($"{fileName}: creating {info.SystemType.FullName} failed, skipped: {error}");
            return null;
        }
        melon.Info = info;
        return melon;
    }

    private static string Describe(IEnumerable<MissingReference> references) =>
        string.Join("; ", references.Select(reference => $"[{reference.Assembly}] {reference.Name}"));
}
