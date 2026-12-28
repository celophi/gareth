namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiRoomResponseViewModel
{
    public required int Code { get; init; }

    public required TestQuestMultiRoomViewModel Room { get; init; }
}
