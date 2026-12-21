using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class EpisodeTicketBookMapping
{
    public static PlayerDataModel WithEpisodeTicketBook(this PlayerDataModel data, Player player) => data with
    {
        EpisodeTickets = [.. player.EpisodeTickets.Select(ticket => new EpisodeTicketDataModel
        {
            MasterQuestEpisodeId = ticket.MasterQuestEpisodeId,
            ConsumedCount = ticket.ConsumedCount,
            LastConsumedAt = ticket.LastConsumedAt?.ToUnixTimeSeconds(),
        })],
    };

    public static EpisodeTicketBook EpisodeTicketBookOf(PlayerDataModel data) => new(data.EpisodeTickets.Select(ticket =>
        new EpisodeTicket(ticket.MasterQuestEpisodeId, ticket.ConsumedCount, UnixTime.FromOrNull(ticket.LastConsumedAt))));
}
