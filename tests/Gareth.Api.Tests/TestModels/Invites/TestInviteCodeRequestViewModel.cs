namespace Gareth.Api.Tests.TestModels.Invites;

public sealed record TestInviteCodeRequestViewModel
{
    public long MasterInviteId { get; set; }

    public string? Hdr { get; set; }
}
