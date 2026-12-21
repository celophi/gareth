namespace Gareth.Api.Tests.TestModels;

public sealed record TestLinkLevelRequestViewModel
{
    public long MasterIdentityId { get; set; }

    public List<TestLinkLevelViewModel?>? LinkLevels { get; set; }

    public string? Hdr { get; set; }
}
