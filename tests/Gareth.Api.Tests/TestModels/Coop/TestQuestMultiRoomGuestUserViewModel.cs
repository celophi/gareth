namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiRoomGuestUserViewModel
{
    public required long UserId { get; init; }

    public required int Number { get; init; }
}
