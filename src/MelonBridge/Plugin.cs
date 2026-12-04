using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MelonBridge.Core;
using Mono.Cecil;

namespace MelonBridge;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "melonbridge";
    public const string Name = "MelonBridge";
    public const string Version = "0.1.0";

    // The folder MelonLoader reads its mods from, so the user's mods stay where they are.
    private const string ModsFolder = "Mods";

    public override void Load()
    {
        Log.LogInfo($"{Name} {Version} loaded");
        var log = new BepInExLog(Log);
        var game = new GameIdentity(UnityEngine.Application.companyName, UnityEngine.Application.productName);
        var modsDirectory = Path.Combine(Paths.GameRootPath, ModsFolder);
        if (!Directory.Exists(modsDirectory))
        {
            Log.LogWarning($"No {modsDirectory} folder: no MelonLoader mod to load");
            return;
        }
        var interop = Path.Combine(Paths.BepInExRootPath, "interop");
        var loader = new ModLoader(new InteropDirectoryCatalog(interop), Resolver(interop, modsDirectory), log, game);
        var files = Directory.GetFiles(modsDirectory, "*.dll")
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .Select(path => new ModFile(Path.GetFileName(path), File.ReadAllBytes(path)));
        Log.LogInfo($"Loading MelonLoader mods from {modsDirectory} for {game.Developer}/{game.Name}");
        var dispatcher = new MelonDispatcher(loader.Load(files), log);

        UnityCallbacks.Dispatcher = dispatcher;
        dispatcher.Initialize();
        SceneCallbacks.Apply(new Harmony(Id), Log);
        IL2CPPChainloader.AddUnityComponent(typeof(UnityCallbacks));
    }

    private static DefaultAssemblyResolver Resolver(string interop, string modsDirectory)
    {
        var resolver = new DefaultAssemblyResolver();
        foreach (var directory in resolver.GetSearchDirectories())
            resolver.RemoveSearchDirectory(directory);
        resolver.AddSearchDirectory(interop);
        resolver.AddSearchDirectory(Paths.BepInExAssemblyDirectory);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location)!);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(Plugin).Assembly.Location)!);
        resolver.AddSearchDirectory(modsDirectory);
        return resolver;
    }
}
