namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestQuestMultiRoomViewModel> Rooms { get; init; }
}
