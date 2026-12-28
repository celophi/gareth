namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserExtendsRequestViewModel
{
    public int UserExtendsType { get; set; }

    public string? Hdr { get; set; }
}
