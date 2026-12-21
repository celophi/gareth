namespace Gareth.Api.Tests.TestModels;

public sealed record TestUserProfileRequestViewModel
{
    public long TargetUserId { get; set; }

    public string? Hdr { get; set; }
}
