namespace Gareth.Api.Tests.TestModels;

public sealed record TestInviteCodeRequestViewModel
{
    public long MasterInviteId { get; set; }

    public string? Hdr { get; set; }
}
