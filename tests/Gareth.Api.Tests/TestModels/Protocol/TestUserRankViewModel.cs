namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestUserRankViewModel
{
    public required long Exp { get; init; }

    public required int Level { get; init; }
}
