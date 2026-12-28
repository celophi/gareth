namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestSupporterGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestQuestFriendSupporterViewModel> Supporters { get; init; }
}
