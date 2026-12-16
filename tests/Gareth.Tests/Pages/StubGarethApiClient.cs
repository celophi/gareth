using Gareth.Services;
using Gareth.Shared;

namespace Gareth.Tests.Pages;

public sealed class StubGarethApiClient : IGarethApiClient
{
    public Func<Task<ServerStatus>> Status { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<Task<IReadOnlyList<AccountSummary>>> Accounts { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<Task<IReadOnlyList<RequestLogEntry>>> Requests { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Status();

    public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(CancellationToken cancellationToken = default) => Accounts();

    public Task<IReadOnlyList<RequestLogEntry>> ListRequestsAsync(int count, CancellationToken cancellationToken = default) => Requests();
}
