namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestClientIdResponseViewModel
{
    public required int Code { get; init; }

    public required long UserId { get; init; }
}
