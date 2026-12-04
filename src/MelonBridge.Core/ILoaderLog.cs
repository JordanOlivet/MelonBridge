namespace MelonBridge.Core;

/// Where the loader reports; BepInEx's log in the game, a list in the tests.
public interface ILoaderLog
{
    void LogInfo(string message);

    void LogWarning(string message);

    void LogError(string message);
}
