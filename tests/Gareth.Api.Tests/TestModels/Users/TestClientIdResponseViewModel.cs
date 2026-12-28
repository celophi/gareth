namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestClientIdResponseViewModel
{
    public int Code { get; init; }

    public long UserId { get; init; }
}
