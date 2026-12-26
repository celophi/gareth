using Gareth.Application.Parties;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Application.Players;

public interface IPlayerService
{
    Task<Player> EnrollAsync(string? xuid, AccountNumber sender);

    Task<Player> GetAsync(UserId userId);

    Task<Player> GetProfileAsync(long targetUserId);

    Task<int> GemsOfAsync(AccountNumber number);

    Task<GemSpendPage> GemSpendPageOfAsync(AccountNumber number, int? offset, int? limit);

    Task<PlayerSave> SignInAsync(UserId userId);

    Task<UserStatus> GetStatusAsync(UserId userId);

    UserStatus StatusOf(Player player);

    IReadOnlyList<GiftRecord> GiftsOf(Player player);

    Task<StaminaRecoveryOutcome> RecoverStaminaAsync(UserId userId, StaminaRecovery recovery);

    Task<(UserStatus UserStatus, PlayerParties Parties)> UpdateProfileAsync(UserId userId, UserUpdate update);

    Task<GrantedRewards> CompleteTutorialsAsync(UserId userId, IEnumerable<long> masterTutorialIds);

    Task<TutorialCharacterChoice> GrantTutorialCharacterAsync(UserId userId, long masterCharacterId);

    IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player);
}
