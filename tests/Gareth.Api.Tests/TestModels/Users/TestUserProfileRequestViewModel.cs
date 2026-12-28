namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserProfileRequestViewModel
{
    public long TargetUserId { get; set; }

    public string? Hdr { get; set; }
}
