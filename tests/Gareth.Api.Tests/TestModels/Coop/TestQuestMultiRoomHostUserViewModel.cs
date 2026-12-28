namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiRoomHostUserViewModel
{
    public required long UserId { get; init; }

    public required string UserName { get; init; }

    public required int UserLevel { get; init; }

    public required long MasterUserTitleId { get; init; }

    public required long MasterCharacterId { get; init; }

    public required int CharacterLevel { get; init; }

    public required int CharacterRarity { get; init; }
}
