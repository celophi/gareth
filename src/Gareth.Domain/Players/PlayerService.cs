using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

internal class PlayerService(
    IPlayerRepository playerRepository,
    IDeviceAccountRepository deviceAccountRepository,
    IMasterDataProvider masterDataProvider,
    IEquipmentLotteryService equipmentLotteryService,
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

    public async Task<Player> SignInAsync(string? userId)
    {
        var player = await GetAsync(userId);
        if (player.Items.Receive(BattleItemTutorial.GiftFor(player)).Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return player;
    }

    public async Task<UserStatus> GetStatusAsync(string? userId) =>
        (await GetAsync(userId)).StatusAt(timeProvider.GetUtcNow());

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
        var rewards = player.CompleteTutorials(masterTutorialIds).SelectMany(masterDataProvider.TutorialRewardsOf).ToList();
        var granted = Grant(player, rewards, 0);
        await playerRepository.UpdateAsync(player);

        return granted;
    }

    public async Task<QuestChapterView> GetQuestChapterAsync(string? userId, long masterQuestChapterId)
    {
        var player = await GetAsync(userId);

        return ViewOf(player, masterQuestChapterId);
    }

    public async Task<QuestFinishOutcome> FinishQuestAsync(string? userId, QuestPlay play)
    {
        var player = await GetAsync(userId);
        player.RecordQuestPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = NewTreasureChestsOf(player, play);
        var record = player.RecordOpenedTreasureChests(
            play.MasterQuestChapterId, newTreasureChests.Select(chest => chest.MasterTreasureChestId));
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var clearRewards = play.IsCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];
        var treasureChestRewards = newTreasureChests.SelectMany(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId));
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var usedItems = player.Items.Use(play.UsedItems);
        var tutorialItems = player.Items.Receive(BattleItemTutorial.GiftFor(player));
        var granted = Grant(player, [.. clearRewards, .. firstClearRewards, .. treasureChestRewards], lucre);
        await playerRepository.UpdateAsync(player);

        return new QuestFinishOutcome(
            player,
            record.ToView(masterInfo),
            isFirstCleared,
            play.IsCleared ? masterInfo.RewardUserExp : 0,
            play.IsCleared ? masterInfo.RewardUnitExp : 0,
            lucre,
            clearRewards,
            granted with { Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)] });
    }

    private List<TreasureChestMasterInfo> NewTreasureChestsOf(Player player, QuestPlay play)
    {
        if (!play.IsCleared || play.OpenedTreasureChestIds.Count == 0)
        {
            return [];
        }

        var newIds = play.OpenedTreasureChestIds.Except(player.QuestChapterAt(play.MasterQuestChapterId).MasterTreasureChestIds).ToHashSet();

        return
        [
            .. masterDataProvider.TreasureChestsOf(play.MasterQuestChapterId)
                .Where(chest => newIds.Contains(chest.MasterTreasureChestId))
                .Where(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId) is { Count: > 0 } rewards
                    && rewards.All(reward => reward.IsKept)),
        ];
    }

    private GrantedRewards Grant(Player player, IReadOnlyList<QuestRewardMasterInfo> rewards, int lucre)
    {
        List<LotteryEquipmentRoll> rolls =
            [.. rewards.Where(reward => reward.IsLotteryEquipment).Select(reward => equipmentLotteryService.Roll(player, reward))];
        List<QuestRewardMasterInfo> received = [.. rewards, .. rolls.SelectMany(roll => roll.RolledRewards)];

        return new GrantedRewards(
            received,
            rolls,
            player.Items.Receive(QuantitiesOf(received, QuestRewardMasterInfo.ItemRewardType)),
            player.Points.Receive(
                QuantitiesOf(received, QuestRewardMasterInfo.PointRewardType).Append(new Balance(Balances.LucrePointId, lucre))));
    }

    private static IEnumerable<Balance> QuantitiesOf(IEnumerable<QuestRewardMasterInfo> rewards, int rewardType) =>
        rewards.Where(reward => reward.RewardType == rewardType).Select(reward => new Balance(reward.RewardItemId, reward.Quantity));

    public async Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        string? userId, IReadOnlyList<Party> parties, int? selectedPartyId)
    {
        var player = await GetAsync(userId);
        player.SetParties(parties, selectedPartyId);
        await playerRepository.UpdateAsync(player);

        return (player.StatusAt(timeProvider.GetUtcNow()), player.PartiesOrStarter());
    }

    public async Task<CharacterRecord> GrantTutorialCharacterAsync(string? userId, long masterCharacterId)
    {
        var player = await GetAsync(userId);

        if (player.HasConfirmedTutorialLottery)
        {
            return player.AllCharacters().FirstOrDefault(character => character.HasMasterCharacter(masterCharacterId))
                ?? throw new GameException(
                    GameErrorType.TutorialLotteryInvalid,
                    $"The tutorial lottery is already confirmed; {masterCharacterId} was not granted.");
        }

        if (!IsInTutorialLotteryPool(masterCharacterId))
        {
            throw new GameException(
                GameErrorType.TutorialLotteryInvalid,
                $"{masterCharacterId} is not a character reward of lottery {Player.TutorialLotteryId}.");
        }

        if (!player.HasCharacter(masterCharacterId))
        {
            var character = masterDataProvider.GetCharacter(masterCharacterId);
            player.GrantCharacter(
                character.MasterCharacterId, character.Rarity, character.MasterWeaponId, timeProvider.GetUtcNow());
        }

        player.ConfirmTutorialLottery(Player.TutorialLotteryId, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return player.AllCharacters().First(character => character.HasMasterCharacter(masterCharacterId));
    }

    private bool IsInTutorialLotteryPool(long masterCharacterId) =>
        masterDataProvider.FindLottery(Player.TutorialLotteryId) is { } lottery
        && masterDataProvider.RateGroupsOf(lottery.MasterLotteryRateGroupId)
            .SelectMany(group => masterDataProvider.RewardsOf(group.MasterLotteryRewardGroupId))
            .Any(reward => reward.IsCharacter && reward.LotteryRewardId == masterCharacterId);

    public IReadOnlyList<PlayerWeapon> WeaponsOf(Player player) =>
        [.. player.AllCharacters()
            .Where(character => character.MasterWeaponId != 0)
            .GroupBy(character => character.MasterWeaponId)
            .Select(weapon => new PlayerWeapon(weapon.Key, weapon.First().RegisteredAt))];

    public IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player) =>
        [.. player.AllCharacters()
            .Where(character => character.MasterWeaponId != 0)
            .Select(character => masterDataProvider.WeaponTypeOf(character.MasterWeaponId))
            .Distinct()
            .Select(weaponType => new WeaponLevel(weaponType, 0, 1))];

    public IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player) =>
        [.. player.QuestChapters.Select(record => record.ToView(masterDataProvider.GetQuestChapter(record.MasterQuestChapterId)))];

    private QuestChapterView ViewOf(Player player, long masterQuestChapterId) =>
        player.QuestChapterAt(masterQuestChapterId).ToView(masterDataProvider.GetQuestChapter(masterQuestChapterId));
}
