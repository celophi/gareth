using Gareth.Domain.Coop;
using Gareth.Domain.Quests;

namespace Gareth.Application.Coop;

public sealed record CoopFinishOutcome(QuestFinishOutcome Quest, IReadOnlyList<CoopMate> Mates);
