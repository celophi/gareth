namespace Gareth.Api.Tests.TestModels;

public sealed record TestInviteRegisterRequestViewModel
{
    public string? InviteCode { get; set; }

    public string? Hdr { get; set; }
}
