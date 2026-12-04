using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MelonLoader;

/// The base of every melon. Only the members the inventoried mods use exist (ADR-001, docs/mod-inventory.md).
public abstract class MelonBase
{
    private static readonly List<MelonBase> AllRegistered = new();

    /// Set by the loader before any callback runs.
    public MelonInfoAttribute Info { get; internal set; } = null!;

    internal static ReadOnlyCollection<MelonBase> AllRegisteredMelons => AllRegistered.AsReadOnly();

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

    internal void Register(MelonInfoAttribute info)
    {
        Info = info;
        RegisterInType();
        AllRegistered.Add(this);
    }

    private protected abstract void RegisterInType();
}
