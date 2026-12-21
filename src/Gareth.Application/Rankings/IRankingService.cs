using Gareth.Domain.Gifts;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Rankings;

namespace Gareth.Application.Rankings;

public interface IRankingService
{
    Task<RankingPage> ListAsync(UserId userId, long masterEventId, int rankOffset, bool selfOnly);

    Task<RankingRecord> ReportAsync(UserId userId, long masterEventId, long targetUserId);

    Task<RankingStanding?> StandingAfterAsync(UserId userId, RankingEntrant? own, RankingSubmission? submission);

    Task<IReadOnlyList<GiftRecord>> PayRewardsAsync(UserId userId);

    Task<IReadOnlyList<RankingParty>> GetPartiesAsync(UserId userId, long masterQuestEpisodeId);

    Task<IReadOnlyList<RankingParty>> SetPartiesAsync(UserId userId, IReadOnlyList<RankingParty> parties);

    Task<RankingParty> RecommendPartyAsync(UserId userId, long masterQuestEpisodeId, int partyId, int attributeType);
}
