using Gareth.Shared;

namespace Gareth.Services;

public class GarethApiClient(HttpClient httpClient) : IGarethApiClient
{
    public async Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ServerStatus>("admin/status", cancellationToken)
            ?? throw new HttpRequestException("The API returned no server status.");

    public async Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<AccountSummary>>("admin/accounts", cancellationToken) ?? [];

    public async Task<IReadOnlyList<RequestLogEntry>> ListRequestsAsync(int count, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<RequestLogEntry>>($"admin/requests?count={count}", cancellationToken) ?? [];
}
