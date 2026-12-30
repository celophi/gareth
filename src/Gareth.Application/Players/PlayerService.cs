using Gareth.Application.Parties;
using Gareth.Application.Quests;
using Gareth.Application.Rankings;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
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
    IRankingService rankingService,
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

    public async Task<PlayerProfile> GetProfileAsync(long targetUserId)
    {
        var player = await ProfiledAsync(UserId.From(targetUserId), targetUserId);

        return new PlayerProfile(StatusOf(player), player.WeaponLevels(masterDataProvider));
    }

    public async Task<string> GetNameAsync(AccountNumber number)
    {
        var userId = UserId.For(number);

        return (await ProfiledAsync(userId, userId.Value)).Profile.Name;
    }

    public async Task<int> GemsOfAsync(AccountNumber number) =>
        (await playerRepository.GetByNumberAsync(number))?.Gems ?? 0;

    public async Task<GemSpendPage> GemSpendPageOfAsync(AccountNumber number, int? offset, int? limit) =>
        GemSpendPage.Of((await playerRepository.GetByNumberAsync(number))?.GemSpends ?? [], timeProvider.GetUtcNow(), offset, limit);

    public async Task<PlayerSave> SignInAsync(UserId userId)
    {
        await rankingService.PayRewardsAsync(userId);

        var player = (await playerChanges.ApplyAsync(userId, player =>
        {
            var tutorialGifts = player.ReceiveTutorialGifts();
            var bonusesSent = player.SendLaunchBonuses(masterDataProvider, timeProvider.GetUtcNow());

            return (Player: player, Changed: tutorialGifts.Count > 0 || bonusesSent);
        }, signIn => signIn.Changed))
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
            await questService.ResumableOfAsync(player),
            now);
    }

    public async Task<UserStatus> GetStatusAsync(UserId userId) =>
        StatusOf(await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound));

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

    public Task<StaminaRecoveryOutcome> RecoverStaminaAsync(UserId userId, StaminaRecovery recovery) =>
        playerChanges.ApplyAsync(userId, player => player.RecoverStamina(recovery, masterDataProvider, timeProvider.GetUtcNow()));

    private UserStatus StatusOf(Player player) => player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider);

    private async Task<Player> ProfiledAsync(UserId? userId, long targetUserId) =>
        (userId is null ? null : await playerRepository.GetByNumberAsync(userId.AccountNumber))
            ?? throw new GameException(GameErrorType.ProfileNotFound, $"No player has user id {targetUserId}.");

    private PlayerParties PartiesOf(Player player) => new(
        player.PartiesWithPower(masterDataProvider),
        player.MultiPartiesWithPower(masterDataProvider),
        player.SupportSlotsWithPower(masterDataProvider));
}
