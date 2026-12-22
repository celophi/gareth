using System.Net;
using System.Text.Json;
using Gareth.Shared;

namespace Gareth.Services;

public class GarethApiClient(HttpClient httpClient) : IGarethApiClient
{
    public async Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ServerStatus>(AdminRoutes.Status, cancellationToken)
            ?? throw new HttpRequestException("The API returned no server status.");

    public async Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<AccountSummary>>(AdminRoutes.Accounts, cancellationToken) ?? [];

    public async Task<IReadOnlyList<RequestLogEntry>> ListRequestsAsync(int count, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<RequestLogEntry>>($"{AdminRoutes.Requests}?count={count}", cancellationToken) ?? [];

    public async Task<GameCalendarStatus> GetCalendarAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<GameCalendarStatus>(AdminRoutes.Calendar, cancellationToken)
            ?? throw new HttpRequestException("The API returned no game date.");

    public Task<GameCalendarStatus> ChangeGameDateAsync(string gameDate, CancellationToken cancellationToken = default) =>
        PutAsync(AdminRoutes.Calendar, new GameDateChange(gameDate), cancellationToken);

    public Task<GameCalendarStatus> OpenEventAsync(long masterQuestEpisodeId, CancellationToken cancellationToken = default) =>
        PutAsync(AdminRoutes.CalendarEvent, new EventOpening(masterQuestEpisodeId), cancellationToken);

    private async Task<GameCalendarStatus> PutAsync<T>(string path, T body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsJsonAsync(path, body, cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpRequestException(await ReasonOfAsync(response, cancellationToken), null, response.StatusCode);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<GameCalendarStatus>(cancellationToken)
            ?? throw new HttpRequestException("The API returned no game date.");
    }

    private static async Task<string> ReasonOfAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            return problem.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text
                ? text
                : problem.GetProperty("title").GetString() ?? "The server refused the change.";
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "The server refused the change.";
        }
    }
}
