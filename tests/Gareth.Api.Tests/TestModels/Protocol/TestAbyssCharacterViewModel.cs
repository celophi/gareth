namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestAbyssCharacterViewModel
{
    public required string CharacterId { get; init; }

    public required long MasterAbyssId { get; init; }

    public required long MasterCharacterId { get; init; }

    public required int UseCount { get; init; }
}
