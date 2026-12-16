using Gareth.Shared;

namespace Gareth.Services;

public interface IGarethApiClient
{
    Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestLogEntry>> ListRequestsAsync(int count, CancellationToken cancellationToken = default);
}
