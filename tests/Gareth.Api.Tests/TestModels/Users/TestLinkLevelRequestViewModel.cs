using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestLinkLevelRequestViewModel
{
    public long MasterIdentityId { get; set; }

    public List<TestLinkLevelViewModel?>? LinkLevels { get; set; }

    public string? Hdr { get; set; }
}
