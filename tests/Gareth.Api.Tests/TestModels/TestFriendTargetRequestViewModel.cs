namespace Gareth.Api.Tests.TestModels;

public sealed record TestFriendTargetRequestViewModel
{
    public long TargetUserId { get; set; }

    public string? Hdr { get; set; }
}
