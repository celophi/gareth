using Gareth.Domain.Players;
using Gareth.Domain.Quests;

namespace Gareth.Application.Quests;

public sealed record QuestStartOutcome(UserStatus Status, QuestChapterView Chapter, IReadOnlyList<EpisodeTicket> Tickets, QuestBattle Battle);
