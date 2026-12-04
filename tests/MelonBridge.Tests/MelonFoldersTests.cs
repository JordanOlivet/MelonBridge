using System.IO;
using MelonBridge.Core;
using MelonLoader.Utils;
using Xunit;

namespace MelonBridge.Tests;

public class MelonFoldersTests
{
    [Fact]
    public void UserDataDirectory_is_the_game_s_UserData_folder()
    {
        var game = Path.Combine(Path.GetTempPath(), "some game");

        MelonFolders.Initialize(game);

        Assert.Equal(Path.Combine(game, "UserData"), MelonEnvironment.UserDataDirectory);
    }
}
