namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestEventOpening
{
    public required long MasterQuestEpisodeId { get; init; }
}
