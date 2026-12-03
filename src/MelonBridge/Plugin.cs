using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace MelonBridge;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "melonbridge";
    public const string Name = "MelonBridge";
    public const string Version = "0.1.0";

    public override void Load()
    {
        Log.LogInfo($"{Name} {Version} loaded");
    }
}
