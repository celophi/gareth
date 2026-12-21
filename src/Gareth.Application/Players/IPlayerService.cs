using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Application.Players;

public interface IPlayerService
{
    Task<Player> EnrollAsync(string? xuid, AccountNumber sender);

    Task<Player> GetAsync(UserId userId);

    Task<Player> GetProfileAsync(long targetUserId);

    Task<int> GemsOfAsync(AccountNumber number);

    Task<Player> SignInAsync(UserId userId);

    Task<UserStatus> GetStatusAsync(UserId userId);

    UserStatus StatusOf(Player player);

    Task<StaminaRecoveryOutcome> RecoverStaminaAsync(UserId userId, StaminaRecovery recovery);

    Task<Player> UpdateProfileAsync(UserId userId, UserUpdate update);

    Task<GrantedRewards> CompleteTutorialsAsync(UserId userId, IEnumerable<long> masterTutorialIds);

    Task<(Player Player, QuestChapterView QuestChapter, QuestBattle Battle)> StartQuestAsync(
        UserId userId, long masterQuestChapterId, IReadOnlyList<QuestEnemy> enemies, bool isRetry, bool chargesStamina);

    Task<QuestContinueOutcome> ContinueQuestAsync(UserId userId);

    Task CancelQuestAsync(UserId userId);

    Task<QuestFinishOutcome> FinishQuestAsync(UserId userId, QuestPlay play);

    Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        UserId userId, IReadOnlyList<Party> parties, int? selectedPartyId);

    Task<CharacterRecord> GrantTutorialCharacterAsync(UserId userId, long masterCharacterId);

    IReadOnlyList<PlayerWeapon> WeaponsOf(Player player);

    IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player);

    IReadOnlyList<LinkLevel> LinkLevelsOf(Player player);

    IReadOnlyList<AbyssRecord> AbyssesOf(Player player);

    IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player);

    IReadOnlyList<EpisodeTicket> TicketsOf(Player player, long masterQuestEpisodeId);

    IReadOnlyList<RankingParty> RankingPartiesOf(Player player);
}
