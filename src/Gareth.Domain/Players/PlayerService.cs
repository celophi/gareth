using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

internal class PlayerService(
    IPlayerRepository playerRepository,
    IDeviceAccountRepository deviceAccountRepository,
    IMasterDataProvider masterDataProvider,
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

    public async Task<UserStatus> GetStatusAsync(string? userId) =>
        (await GetAsync(userId)).StatusAt(timeProvider.GetUtcNow());

    public async Task<Player> UpdateProfileAsync(string? userId, UserUpdate update)
    {
        var player = await GetAsync(userId);
        player.UpdateProfile(update.Name, update.Comment, update.Gender, update.FavoriteMasterCharacterId);
        await playerRepository.UpdateAsync(player);

        return player;
    }

    public async Task<Player> CompleteTutorialsAsync(string? userId, IEnumerable<long> masterTutorialIds)
    {
        var player = await GetAsync(userId);
        player.CompleteTutorials(masterTutorialIds);
        await playerRepository.UpdateAsync(player);

        return player;
    }

    public async Task<QuestChapterView> GetQuestChapterAsync(string? userId, long masterQuestChapterId)
    {
        var player = await GetAsync(userId);

        return ViewOf(player, masterQuestChapterId);
    }

    public async Task<QuestFinishOutcome> FinishQuestAsync(string? userId, long masterQuestChapterId, bool isCleared, int clearTime)
    {
        var player = await GetAsync(userId);
        var record = player.RecordQuestPlay(masterQuestChapterId, isCleared, clearTime);
        await playerRepository.UpdateAsync(player);

        var masterInfo = masterDataProvider.GetQuestChapter(masterQuestChapterId);
        var isFirstCleared = isCleared && record.ClearCount == 1;
        var clearRewards = isCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];

        return new QuestFinishOutcome(
            player,
            record.ToView(masterInfo),
            isFirstCleared,
            isCleared ? masterInfo.RewardUserExp : 0,
            isCleared ? masterInfo.RewardUnitExp : 0,
            isCleared ? masterInfo.RewardGold : 0,
            clearRewards,
            firstClearRewards,
            [.. clearRewards.Concat(firstClearRewards).Where(reward => reward.IsLotteryEquipment).Select(RollLotteryEquipment)]);
    }

    private LotteryEquipmentRoll RollLotteryEquipment(QuestRewardMasterInfo lotteryReward) =>
        new(
            lotteryReward,
            [
                .. masterDataProvider.LotteryEquipmentsOf(lotteryReward.RewardItemId)
                    .Where(row => row.IsFixedReward)
                    .GroupBy(row => row.Group)
                    .Select(PickWeighted)
                    .Select(row => masterDataProvider.FindReward(row.MasterRewardId))
                    .OfType<QuestRewardMasterInfo>(),
            ]);

    private LotteryEquipmentMasterInfo PickWeighted(IEnumerable<LotteryEquipmentMasterInfo> rows)
    {
        var candidates = rows.ToList();
        var roll = randomProvider.NextInt(Math.Max(1, candidates.Sum(row => row.Rate)));

        foreach (var row in candidates)
        {
            if (roll < row.Rate)
            {
                return row;
            }

            roll -= row.Rate;
        }

        return candidates[^1];
    }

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
