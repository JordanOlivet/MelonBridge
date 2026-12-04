using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;

namespace MelonLoader;

/// The base of every melon. Only the members the inventoried mods use exist (ADR-001, docs/mod-inventory.md).
public abstract class MelonBase
{
    // For the static logger's stack walk; logging may come from any thread.
    private static readonly ConcurrentDictionary<Assembly, MelonBase> Registered = new();

    /// Set by the loader before any callback runs.
    public MelonInfoAttribute Info { get; internal set; } = null!;

    /// Created at registration, named after the melon, as in MelonLoader 0.7.3.
    public MelonLogger.Instance LoggerInstance { get; private set; } = null!;

    private HarmonyLib.Harmony? harmony;

    /// The melon's Harmony instance, with MelonLoader's id. Created on first use rather than at registration:
    /// the bridge's tests run on a runtime where HarmonyX cannot be constructed. Once, even from two threads.
    public HarmonyLib.Harmony HarmonyInstance => LazyInitializer.EnsureInitialized(ref harmony, () => new HarmonyLib.Harmony(HarmonyId));

    /// MelonLoader 0.7.3's id: the assembly's full name and the melon's name.
    internal string HarmonyId => $"{GetType().Assembly.FullName}:{Info.Name}";

    public virtual void OnInitializeMelon()
    {
    }

    public virtual void OnLateInitializeMelon()
    {
    }

    public virtual void OnUpdate()
    {
    }

    public virtual void OnLateUpdate()
    {
    }

    public virtual void OnGUI()
    {
    }

    public virtual void OnDeinitializeMelon()
    {
    }

    internal void Register()
    {
        // MelonLoader takes the color from a MelonColor attribute, which no inventoried mod sets.
        LoggerInstance = new MelonLogger.Instance(Info.Name, MelonLogger.DefaultMelonColor);
        RegisterInType();
        Registered.TryAdd(GetType().Assembly, this);
    }

    internal static MelonBase? ByAssembly(Assembly assembly) => Registered.TryGetValue(assembly, out var melon) ? melon : null;

    private protected abstract void RegisterInType();
}
