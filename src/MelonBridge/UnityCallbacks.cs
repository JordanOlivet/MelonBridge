using System;
using System.Diagnostics.CodeAnalysis;
using MelonBridge.Core;

namespace MelonBridge;

/// Unity's per-frame and quit messages, forwarded to the melons, as MelonLoader's support component does.
/// Injected into IL2CPP and added to BepInEx's persistent manager object by the plugin.
[SuppressMessage("Performance", "CA1822", Justification = "Unity sends its messages to an instance.")]
public sealed class UnityCallbacks : UnityEngine.MonoBehaviour
{
    private static bool started;

    public UnityCallbacks(IntPtr handle)
        : base(handle)
    {
    }

    internal static MelonDispatcher? Dispatcher { get; set; }

    // MelonLoader runs OnLateInitializeMelon from its component's first Start.
    public void Start()
    {
        if (started)
            return;
        started = true;
        Dispatcher?.LateInitialize();
    }

    public void Update() => Dispatcher?.Update();

    public void LateUpdate() => Dispatcher?.LateUpdate();

    public void OnGUI() => Dispatcher?.Gui();

    // The mods first, then their preferences to disk, as MelonLoader saves them when it quits.
    public void OnApplicationQuit()
    {
        Dispatcher?.Deinitialize();
        Preferences.Save();
    }
}
