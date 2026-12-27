using Gareth.Application.Rankings;
using Gareth.Domain.Quests;

namespace Gareth.Application.Quests;

public sealed record QuestFinish(QuestFinishOutcome Outcome, RankingStanding? Standing);
