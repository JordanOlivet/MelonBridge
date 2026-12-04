namespace MelonLoader;

/// The base of every melon. Only the members the inventoried mods use exist (ADR-001, docs/mod-inventory.md).
public abstract class MelonBase
{
    /// Set by the loader before any callback runs.
    public MelonInfoAttribute Info { get; internal set; } = null!;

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

    internal void Register() => RegisterInType();

    private protected abstract void RegisterInType();
}
