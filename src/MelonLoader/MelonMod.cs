namespace MelonLoader;

/// The base of a mod.
public abstract class MelonMod : MelonTypeBase<MelonMod>
{
    public virtual void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
    }

    public virtual void OnSceneWasUnloaded(int buildIndex, string sceneName)
    {
    }
}
