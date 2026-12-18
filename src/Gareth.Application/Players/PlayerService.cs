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
        var granted = player.CompleteTutorials(masterTutorialIds, masterDataProvider, equipmentLotteryService);
        await playerRepository.UpdateAsync(player);

        return granted;
    }

    public async Task<(Player Player, QuestChapterView QuestChapter, QuestBattle Battle)> StartQuestAsync(
        string? userId, long masterQuestChapterId, IReadOnlyList<QuestEnemy> enemies)
    {
        var player = await GetAsync(userId);
        var battle = player.StartQuest(masterQuestChapterId, enemies, masterDataProvider, randomProvider);
        await playerRepository.UpdateAsync(player);

        return (player, ViewOf(player, masterQuestChapterId), battle);
    }

    public async Task<QuestFinishOutcome> FinishQuestAsync(string? userId, QuestPlay play)
    {
        var player = await GetAsync(userId);
        var outcome = player.FinishQuest(play, masterDataProvider, equipmentLotteryService);
        await playerRepository.UpdateAsync(player);

        return outcome;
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
        var choice = player.ChooseTutorialCharacter(masterCharacterId, masterDataProvider, timeProvider.GetUtcNow());

        if (choice.IsNewlyConfirmed)
        {
            await playerRepository.UpdateAsync(player);
        }

        return choice.Character;
    }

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
