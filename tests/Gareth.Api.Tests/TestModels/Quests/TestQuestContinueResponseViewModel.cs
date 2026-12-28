using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestContinueResponseViewModel
{
    public required int Code { get; init; }

    public required int RemainingContinueCount { get; init; }

    public required TestGemViewModel Gem { get; init; }
}
