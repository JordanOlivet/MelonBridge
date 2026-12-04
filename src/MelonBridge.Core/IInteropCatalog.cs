namespace MelonBridge.Core;

/// The interop assemblies BepInEx generated for the game, and the types they define.
public interface IInteropCatalog
{
    bool HasAssembly(string assemblyName);

    /// Full name of a top-level type, namespace included ("FMOD.Studio.EventInstance", "CarController").
    bool HasType(string assemblyName, string fullName);
}
