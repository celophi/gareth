namespace Gareth.Api.Tests.TestModels;

public sealed record TestTutorialLotterySetsRequestViewModel
{
    public long MasterCharacterId { get; set; }

    public string? Hdr { get; set; }
}
