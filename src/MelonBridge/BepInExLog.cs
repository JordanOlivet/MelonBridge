using BepInEx.Logging;
using MelonBridge.Core;

namespace MelonBridge;

internal sealed class BepInExLog : ILoaderLog
{
    private readonly ManualLogSource source;

    public BepInExLog(ManualLogSource source)
    {
        this.source = source;
    }

    public void LogInfo(string message) => source.LogInfo(message);

    public void LogWarning(string message) => source.LogWarning(message);

    public void LogError(string message) => source.LogError(message);
}
