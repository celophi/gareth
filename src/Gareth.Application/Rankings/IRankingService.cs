using Gareth.Domain.Gifts;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Rankings;

namespace Gareth.Application.Rankings;

public interface IRankingService
{
    Task<RankingPage> ListAsync(string? userId, long masterEventId, int rankOffset, bool selfOnly);

    Task<RankingRecord> ReportAsync(string? userId, long masterEventId, long targetUserId);

    Task<RankingStanding?> StandingAfterAsync(Player player, RankingSubmission? submission);

    Task<IReadOnlyList<GiftRecord>> PayRewardsAsync(string? userId);

    Task<IReadOnlyList<RankingParty>> GetPartiesAsync(string? userId, long masterQuestEpisodeId);

    Task<IReadOnlyList<RankingParty>> SetPartiesAsync(string? userId, IReadOnlyList<RankingParty> parties);

    Task<RankingParty> RecommendPartyAsync(string? userId, long masterQuestEpisodeId, int partyId, int attributeType);
}
