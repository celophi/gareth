namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartySlotRequestViewModel
{
    public string? MainCharacterId { get; set; }

    public string? SubCharacterId { get; set; }

    public long? MainScore { get; set; }

    public long? SubScore { get; set; }
}
