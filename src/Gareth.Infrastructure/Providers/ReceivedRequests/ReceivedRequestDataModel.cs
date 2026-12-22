namespace Gareth.Infrastructure.Providers.ReceivedRequests;

internal sealed record ReceivedRequestDataModel
{
    public string ContentHash { get; init; } = string.Empty;

    public DateTime ForgetAt { get; init; }
}
