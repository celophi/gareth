namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestQuestPartyCharacterViewModel
{
    public required string CharacterId { get; init; }

    public required long MasterCharacterId { get; init; }

    public required int Exp { get; init; }

    public required int Rarity { get; init; }

    public required int Level { get; init; }

    public required bool IsSupport { get; init; }

    public required bool IsLinkLevelUp { get; init; }
}
