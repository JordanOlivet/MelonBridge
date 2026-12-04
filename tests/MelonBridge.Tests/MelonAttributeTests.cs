using MelonLoader;
using Xunit;

namespace MelonBridge.Tests;

public class MelonAttributeTests
{
    [Theory]
    [InlineData("Funselektor", "over the hill", true)]
    [InlineData("funselektor", "over the hill", false)]
    [InlineData("Funselektor", "another game", false)]
    [InlineData(null, "over the hill", true)]
    [InlineData("Funselektor", "", true)]
    [InlineData("UNKNOWN", "another game", true)]
    [InlineData(null, null, true)]
    public void MelonGame_matches_as_MelonLoader_does(string? developer, string? name, bool compatible)
    {
        Assert.Equal(compatible, new MelonGameAttribute(developer, name).IsCompatible("Funselektor", "over the hill"));
    }

    [Fact]
    public void MelonInfo_takes_MelonLoader_s_defaults()
    {
        var info = new MelonInfoAttribute(typeof(MelonAttributeTests), null!, "", null!);

        Assert.Equal(("UNKNOWN", "1.0.0", "UNKNOWN"), (info.Name, info.Version, info.Author));
    }
}
