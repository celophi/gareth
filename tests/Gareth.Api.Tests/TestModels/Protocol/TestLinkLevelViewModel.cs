namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestLinkLevelViewModel
{
    public required long MasterIdentityId { get; init; }

    public required int Exp { get; init; }

    public required int Level { get; init; }

    public required int ReceivedLevel { get; init; }

    public required bool IsConfirmed { get; init; }
}
