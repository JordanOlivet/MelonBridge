using System.IO;
using MelonLoader.Utils;

namespace MelonBridge.Core;

/// MelonLoader's folders, rooted at the game's folder as MelonLoader's default configuration roots them.
public static class MelonFolders
{
    public static void Initialize(string gameRootDirectory) =>
        MelonEnvironment.UserDataDirectory = Path.Combine(gameRootDirectory, "UserData");
}
