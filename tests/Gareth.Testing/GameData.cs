using Xunit;

namespace Gareth.Testing;

public static class GameData
{
    public const string Trait = "Requires";
    public const string Value = "GameData";
    public const string Variable = "GARETH_REQUIRE_GAME_DATA";

    public static void Require(bool isAvailable, string reason)
    {
        if (isAvailable)
        {
            return;
        }

        Assert.False(
            Environment.GetEnvironmentVariable(Variable) == "1",
            $"{reason} {Variable}=1 makes this a failure instead of a skip.");
        Assert.Skip(reason);
    }
}
