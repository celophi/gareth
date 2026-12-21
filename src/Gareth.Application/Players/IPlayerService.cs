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

    Task<Player> GetAsync(string? userId);

    Task<int> GemsOfAsync(AccountNumber number);

    Task<Player> SignInAsync(string? userId);

    Task<UserStatus> GetStatusAsync(string? userId);

    UserStatus StatusOf(Player player);

    Task<StaminaRecoveryOutcome> RecoverStaminaAsync(string? userId, StaminaRecovery recovery);

    Task<Player> UpdateProfileAsync(string? userId, UserUpdate update);

    Task<GrantedRewards> CompleteTutorialsAsync(string? userId, IEnumerable<long> masterTutorialIds);

    Task<(Player Player, QuestChapterView QuestChapter, QuestBattle Battle)> StartQuestAsync(
        string? userId, long masterQuestChapterId, IReadOnlyList<QuestEnemy> enemies, bool isRetry, bool chargesStamina);

    Task<QuestContinueOutcome> ContinueQuestAsync(string? userId);

    Task CancelQuestAsync(string? userId);

    Task<QuestFinishOutcome> FinishQuestAsync(string? userId, QuestPlay play);

    Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        string? userId, IReadOnlyList<Party> parties, int? selectedPartyId);

    Task<CharacterRecord> GrantTutorialCharacterAsync(string? userId, long masterCharacterId);

    IReadOnlyList<PlayerWeapon> WeaponsOf(Player player);

    IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player);

    IReadOnlyList<AbyssRecord> AbyssesOf(Player player);

    IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player);

    IReadOnlyList<EpisodeTicket> TicketsOf(Player player, long masterQuestEpisodeId);

    IReadOnlyList<RankingParty> RankingPartiesOf(Player player);
}
