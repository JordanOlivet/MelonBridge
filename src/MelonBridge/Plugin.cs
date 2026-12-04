using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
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

    // The folder MelonLoader reads its mods from and its preferences file, so the user's mods and
    // settings stay where they are.
    private const string ModsFolder = "Mods";
    private const string PreferencesFile = "MelonPreferences.cfg";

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
        MelonLogging.Connect(section => new BepInExLog(Logger.CreateLogSource(section)));
        MelonFolders.Initialize(Paths.GameRootPath);
        // Connected even when Dobby is missing: an Attach then fails with a log line rather than an exception.
        Dobby.Load(Log);
        NativeHookBackend.Connect(Dobby.Attach);
        var preferences = Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, PreferencesFile);
        if (Preferences.Open(preferences))
            Log.LogInfo($"Preferences read from {preferences}");
        Log.LogInfo($"Loading MelonLoader mods from {modsDirectory} for {game.Developer}/{game.Name}");
        IReadOnlyList<MelonLoader.MelonMod> melons;
        using (var resolver = Resolver(interop, modsDirectory))
            melons = new ModLoader(new InteropDirectoryCatalog(interop), resolver, log, game).Load(ReadMods(modsDirectory));
        // Before OnInitializeMelon, as MelonLoader patches the mods' Harmony classes (ADR-010).
        new HarmonyAutoPatch((melon, type) => melon.HarmonyInstance.CreateClassProcessor(type, false).Patch()?.Count ?? 0, log).Apply(melons);
        var dispatcher = new MelonDispatcher(melons);

        UnityCallbacks.Dispatcher = dispatcher;
        dispatcher.Initialize();
        // The component first: a scene hook that fails must not cost the per-frame callbacks.
        IL2CPPChainloader.AddUnityComponent(typeof(UnityCallbacks));
        SceneCallbacks.Apply(new Harmony(Id), Log);
    }

    private List<ModFile> ReadMods(string modsDirectory)
    {
        var files = new List<ModFile>();
        foreach (var path in Directory.GetFiles(modsDirectory, "*.dll").OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal))
        {
            try
            {
                files.Add(new ModFile(Path.GetFileName(path), File.ReadAllBytes(path)));
            }
            catch (IOException error)
            {
                Log.LogError($"{Path.GetFileName(path)}: cannot be read, skipped: {error.Message}");
            }
        }
        return files;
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
