using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Players;

internal class PlayerService(
    IPlayerRepository playerRepository,
    IDeviceAccountRepository deviceAccountRepository,
    IMasterDataProvider masterDataProvider,
    IEquipmentLotteryService equipmentLotteryService,
    IRandomProvider randomProvider,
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

    public async Task<Player> GetAsync(string? userId) =>
        await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

    public async Task<int> GemsOfAsync(AccountNumber number) =>
        (await playerRepository.GetByNumberAsync(number))?.Gems ?? 0;

    public async Task<Player> SignInAsync(string? userId)
    {
        var player = await GetAsync(userId);
        if (player.ReceiveTutorialGifts().Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return player;
    }

    public async Task<UserStatus> GetStatusAsync(string? userId) =>
        StatusOf(await GetAsync(userId));

    public UserStatus StatusOf(Player player) => player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider);

    public async Task<Player> UpdateProfileAsync(string? userId, UserUpdate update)
    {
        var player = await GetAsync(userId);
        player.UpdateProfile(update.Name, update.Comment, update.Gender, update.FavoriteMasterCharacterId);
        await playerRepository.UpdateAsync(player);

        return player;
    }

    public async Task<GrantedRewards> CompleteTutorialsAsync(string? userId, IEnumerable<long> masterTutorialIds)
    {
        var player = await GetAsync(userId);
        var granted = player.CompleteTutorials(masterTutorialIds, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return granted;
    }

    public async Task<(Player Player, QuestChapterView QuestChapter, QuestBattle Battle)> StartQuestAsync(
        string? userId, long masterQuestChapterId, IReadOnlyList<QuestEnemy> enemies, bool isRetry, bool chargesStamina)
    {
        var player = await GetAsync(userId);
        var battle = player.StartQuest(masterQuestChapterId, enemies, masterDataProvider, randomProvider, isRetry, chargesStamina, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return (player, ViewOf(player, masterQuestChapterId), battle);
    }

    public async Task<QuestContinueOutcome> ContinueQuestAsync(string? userId)
    {
        var player = await GetAsync(userId);
        var outcome = player.ContinueQuest(masterDataProvider);
        await playerRepository.UpdateAsync(player);

        return outcome;
    }

    public async Task CancelQuestAsync(string? userId)
    {
        var player = await GetAsync(userId);
        player.CancelQuest();
        await playerRepository.UpdateAsync(player);
    }

    public async Task<QuestFinishOutcome> FinishQuestAsync(string? userId, QuestPlay play)
    {
        var player = await GetAsync(userId);
        var outcome = player.FinishQuest(play, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return outcome;
    }

    public async Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        string? userId, IReadOnlyList<Party> parties, int? selectedPartyId)
    {
        var player = await GetAsync(userId);
        player.SetParties(parties, selectedPartyId);
        await playerRepository.UpdateAsync(player);

        return (StatusOf(player), player.PartiesOrStarter());
    }

    public async Task<CharacterRecord> GrantTutorialCharacterAsync(string? userId, long masterCharacterId)
    {
        var player = await GetAsync(userId);
        var choice = player.ChooseTutorialCharacter(masterCharacterId, masterDataProvider, timeProvider.GetUtcNow());

        if (choice.IsNewlyConfirmed)
        {
            await playerRepository.UpdateAsync(player);
        }

        return choice.Character;
    }

    public IReadOnlyList<PlayerWeapon> WeaponsOf(Player player) => player.Weapons;

    public IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player) => player.WeaponLevels(masterDataProvider);

    public IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player) =>
        [.. player.QuestChapters.Select(record => record.ToView(masterDataProvider.GetQuestChapter(record.MasterQuestChapterId)))];

    private QuestChapterView ViewOf(Player player, long masterQuestChapterId) =>
        player.QuestChapterAt(masterQuestChapterId).ToView(masterDataProvider.GetQuestChapter(masterQuestChapterId));

    public async Task<StaminaRecoveryOutcome> RecoverStaminaAsync(string? userId, StaminaRecovery recovery)
    {
        var player = await GetAsync(userId);
        var outcome = player.RecoverStamina(recovery, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return outcome;
    }
}
