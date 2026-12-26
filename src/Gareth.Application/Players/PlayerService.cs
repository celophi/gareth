using Gareth.Application.Parties;
using Gareth.Application.Quests;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Inventories;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Application.Players;

internal class PlayerService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IDeviceAccountRepository deviceAccountRepository,
    IMasterDataProvider masterDataProvider,
    IEquipmentLotteryService equipmentLotteryService,
    IQuestService questService,
    TimeProvider timeProvider) : IPlayerService
{
    public async Task<Player> EnrollAsync(string? xuid, AccountNumber sender)
    {
        var number = XUid.Parse(xuid).AccountNumber;
        if (number != sender)
        {
            throw new GameException(GameErrorType.XUidNotOwned);
        }

        var account = await deviceAccountRepository.GetByNumberAsync(number)
            ?? throw new GameException(GameErrorType.AccountNotFound);

        return await playerRepository.AddIfAbsentAsync(Player.Enroll(account.Number, timeProvider.GetUtcNow()));
    }

    public async Task<Player> GetAsync(UserId userId) =>
        await playerRepository.GetByNumberAsync(userId.AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

    public async Task<Player> GetProfileAsync(long targetUserId) =>
        (UserId.From(targetUserId) is { } userId ? await playerRepository.GetByNumberAsync(userId.AccountNumber) : null)
            ?? throw new GameException(GameErrorType.ProfileNotFound, $"No player has user id {targetUserId}.");

    public async Task<int> GemsOfAsync(AccountNumber number) =>
        (await playerRepository.GetByNumberAsync(number))?.Gems ?? 0;

    public async Task<GemSpendPage> GemSpendPageOfAsync(AccountNumber number, int? offset, int? limit) =>
        GemSpendPage.Of((await playerRepository.GetByNumberAsync(number))?.GemSpends ?? [], timeProvider.GetUtcNow(), offset, limit);

    public async Task<PlayerSave> SignInAsync(UserId userId)
    {
        var player = (await playerChanges.ApplyAsync(userId, player => (Player: player, Gifts: player.ReceiveTutorialGifts()), signIn => signIn.Gifts.Count > 0))
            .Player;
        var now = timeProvider.GetUtcNow();

        return new PlayerSave(
            player,
            player.WeaponLevels(masterDataProvider),
            player.LinkLevels(masterDataProvider),
            PartiesOf(player),
            questService.ChaptersOf(player),
            player.AbyssRecords(masterDataProvider, now),
            player.RankingParties(masterDataProvider, now),
            await questService.ResumableOfAsync(player));
    }

    public async Task<UserStatus> GetStatusAsync(UserId userId) =>
        StatusOf(await GetAsync(userId));

    public UserStatus StatusOf(Player player) => player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider);

    public IReadOnlyList<GiftRecord> GiftsOf(Player player) => player.GiftsAt(timeProvider.GetUtcNow());

    public Task<(UserStatus UserStatus, PlayerParties Parties)> UpdateProfileAsync(UserId userId, UserUpdate update) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.UpdateProfile(update.Name, update.Comment, update.Gender, update.FavoriteMasterCharacterId);

            return (StatusOf(player), PartiesOf(player));
        });

    public Task<GrantedRewards> CompleteTutorialsAsync(UserId userId, IEnumerable<long> masterTutorialIds) =>
        playerChanges.ApplyAsync(userId, player => player.CompleteTutorials(masterTutorialIds, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow()));

    public Task<TutorialCharacterChoice> GrantTutorialCharacterAsync(UserId userId, long masterCharacterId) =>
        playerChanges.ApplyAsync(
            userId,
            player => player.ChooseTutorialCharacter(masterCharacterId, masterDataProvider, timeProvider.GetUtcNow()),
            choice => choice.IsNewlyConfirmed);

    public IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player) => player.WeaponLevels(masterDataProvider);

    public Task<StaminaRecoveryOutcome> RecoverStaminaAsync(UserId userId, StaminaRecovery recovery) =>
        playerChanges.ApplyAsync(userId, player => player.RecoverStamina(recovery, masterDataProvider, timeProvider.GetUtcNow()));

    private PlayerParties PartiesOf(Player player) => new(
        player.PartiesWithPower(masterDataProvider),
        player.MultiPartiesWithPower(masterDataProvider),
        player.SupportSlotsWithPower(masterDataProvider));
}
