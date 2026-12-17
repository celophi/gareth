using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public interface IPlayerService
{
    Task<Player> EnrollAsync(string? xuid, AccountNumber sender);

    Task<Player> GetAsync(string? userId);

    Task<Player> SignInAsync(string? userId);

    Task<UserStatus> GetStatusAsync(string? userId);

    Task<Player> UpdateProfileAsync(string? userId, UserUpdate update);

    Task<GrantedRewards> CompleteTutorialsAsync(string? userId, IEnumerable<long> masterTutorialIds);

    Task<QuestChapterView> GetQuestChapterAsync(string? userId, long masterQuestChapterId);

    Task<QuestFinishOutcome> FinishQuestAsync(string? userId, QuestPlay play);

    Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        string? userId, IReadOnlyList<Party> parties, int? selectedPartyId);

    Task<CharacterRecord> GrantTutorialCharacterAsync(string? userId, long masterCharacterId);

    IReadOnlyList<PlayerWeapon> WeaponsOf(Player player);

    IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player);

    IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player);
}
