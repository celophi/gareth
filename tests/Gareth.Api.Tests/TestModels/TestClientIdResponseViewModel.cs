namespace Gareth.Api.Tests.TestModels;

public record TestClientIdResponseViewModel
{
    public int Code { get; init; }

    public long UserId { get; init; }
}
