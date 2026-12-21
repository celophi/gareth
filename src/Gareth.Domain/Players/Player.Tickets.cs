using Gareth.Domain.Providers;
using Gareth.Domain.Quests;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private EpisodeTicketBook _ticketBook = EpisodeTicketBook.Empty;

    public IReadOnlyList<EpisodeTicket> EpisodeTickets => _ticketBook.Tickets;

    public IReadOnlyList<EpisodeTicket> TicketsFor(long masterQuestEpisodeId, IMasterDataProvider masterDataProvider) =>
        _ticketBook.TicketsFor(masterDataProvider.FindPlayLimit(masterQuestEpisodeId));
}
