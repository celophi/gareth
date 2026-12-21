using Gareth.Domain.Quests;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record QuestEpisodeTicketStructViewModel(
    long MasterQuestEpisodeId,
    int ConsumedTicketCount,
    int ChargedTicketCount,
    int ChargedCount,
    GameTime LastConsumedAt,
    GameTime LastChargedAt)
{
    public static QuestEpisodeTicketStructViewModel From(EpisodeTicket ticket) => new(
        ticket.MasterQuestEpisodeId,
        ticket.ConsumedCount,
        0,
        0,
        GameTime.Of(ticket.LastConsumedAt),
        GameTime.None);
}
