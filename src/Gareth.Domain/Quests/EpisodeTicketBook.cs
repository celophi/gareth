using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public sealed class EpisodeTicketBook(IEnumerable<EpisodeTicket> tickets)
{
    private readonly Dictionary<long, EpisodeTicket> _tickets = tickets.ToDictionary(ticket => ticket.MasterQuestEpisodeId);

    public static EpisodeTicketBook Empty => new([]);

    public IReadOnlyList<EpisodeTicket> Tickets => [.. _tickets.Values.OrderBy(ticket => ticket.MasterQuestEpisodeId)];

    internal EpisodeTicket TicketOf(long masterQuestEpisodeId) =>
        _tickets.TryGetValue(masterQuestEpisodeId, out var ticket) ? ticket : EpisodeTicket.Fresh(masterQuestEpisodeId);

    internal IReadOnlyList<EpisodeTicket> TicketsFor(EpisodePlayLimitMasterInfo? limit) =>
        limit is { IsUnlimited: false } ? [TicketOf(limit.MasterQuestEpisodeId)] : [];

    internal void EnsureLeft(EpisodePlayLimitMasterInfo? limit, DateTimeOffset now, GameRegion region)
    {
        if (limit is { IsUnlimited: false } && TicketOf(limit.MasterQuestEpisodeId).RemainingIn(limit, now, region) <= 0)
        {
            throw new GameException(
                GameErrorType.EpisodeNoTriesLeft,
                $"No tries are left for episode {limit.MasterQuestEpisodeId} until it resets.");
        }
    }

    internal IReadOnlyList<EpisodeTicket> Consume(EpisodePlayLimitMasterInfo? limit, DateTimeOffset now, GameRegion region)
    {
        if (limit is not { IsUnlimited: false })
        {
            return [];
        }

        var ticket = TicketOf(limit.MasterQuestEpisodeId).Consume(limit, now, region);
        _tickets[ticket.MasterQuestEpisodeId] = ticket;

        return [ticket];
    }
}
