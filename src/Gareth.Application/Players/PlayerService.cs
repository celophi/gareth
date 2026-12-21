using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Application.Players;

internal class PlayerService(
    IPlayerChanges playerChanges,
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

    public async Task<Player> GetAsync(UserId userId) =>
        await playerRepository.GetByNumberAsync(userId.AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

    public async Task<Player> GetProfileAsync(long targetUserId) =>
        (UserId.From(targetUserId) is { } userId ? await playerRepository.GetByNumberAsync(userId.AccountNumber) : null)
            ?? throw new GameException(GameErrorType.ProfileNotFound, $"No player has user id {targetUserId}.");

    public async Task<int> GemsOfAsync(AccountNumber number) =>
        (await playerRepository.GetByNumberAsync(number))?.Gems ?? 0;

    public async Task<Player> SignInAsync(UserId userId) =>
        (await playerChanges.ApplyAsync(userId, player => (Player: player, Gifts: player.ReceiveTutorialGifts()), signIn => signIn.Gifts.Count > 0))
            .Player;

    public async Task<UserStatus> GetStatusAsync(UserId userId) =>
        StatusOf(await GetAsync(userId));

    public UserStatus StatusOf(Player player) => player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider);

    public Task<Player> UpdateProfileAsync(UserId userId, UserUpdate update) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.UpdateProfile(update.Name, update.Comment, update.Gender, update.FavoriteMasterCharacterId);

            return player;
        });

    public Task<GrantedRewards> CompleteTutorialsAsync(UserId userId, IEnumerable<long> masterTutorialIds) =>
        playerChanges.ApplyAsync(userId, player => player.CompleteTutorials(masterTutorialIds, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow()));

    public Task<(Player Player, QuestChapterView QuestChapter, QuestBattle Battle)> StartQuestAsync(
        UserId userId, long masterQuestChapterId, IReadOnlyList<QuestEnemy> enemies, bool isRetry, bool chargesStamina) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var battle = player.StartQuest(
                masterQuestChapterId, enemies, masterDataProvider, randomProvider, isRetry, chargesStamina, timeProvider.GetUtcNow());

            return (player, ViewOf(player, masterQuestChapterId), battle);
        });

    public Task<QuestContinueOutcome> ContinueQuestAsync(UserId userId) =>
        playerChanges.ApplyAsync(userId, player => player.ContinueQuest(masterDataProvider));

    public Task CancelQuestAsync(UserId userId) =>
        playerChanges.ApplyAsync(userId, player => player.CancelQuest());

    public Task<QuestFinishOutcome> FinishQuestAsync(UserId userId, QuestPlay play) =>
        playerChanges.ApplyAsync(userId, player => player.FinishQuest(play, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow()));

    public Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        UserId userId, IReadOnlyList<Party> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetParties(parties, selectedPartyId);

            return (StatusOf(player), player.PartiesOrStarter());
        });

    public async Task<CharacterRecord> GrantTutorialCharacterAsync(UserId userId, long masterCharacterId) =>
        (await playerChanges.ApplyAsync(
            userId,
            player => player.ChooseTutorialCharacter(masterCharacterId, masterDataProvider, timeProvider.GetUtcNow()),
            choice => choice.IsNewlyConfirmed))
            .Character;

    public IReadOnlyList<PlayerWeapon> WeaponsOf(Player player) => player.Weapons;

    public IReadOnlyList<WeaponLevel> WeaponLevelsOf(Player player) => player.WeaponLevels(masterDataProvider);

    public IReadOnlyList<LinkLevel> LinkLevelsOf(Player player) => player.LinkLevels(masterDataProvider);

    public IReadOnlyList<AbyssRecord> AbyssesOf(Player player) => player.AbyssRecords(masterDataProvider, timeProvider.GetUtcNow());

    public IReadOnlyList<EpisodeTicket> TicketsOf(Player player, long masterQuestEpisodeId) =>
        player.TicketsFor(masterQuestEpisodeId, masterDataProvider);

    public IReadOnlyList<RankingParty> RankingPartiesOf(Player player) => player.RankingParties(masterDataProvider, timeProvider.GetUtcNow());

    public IReadOnlyList<QuestChapterView> QuestChaptersOf(Player player) =>
        [.. player.QuestChapters.Select(record => record.ToView(masterDataProvider.GetQuestChapter(record.MasterQuestChapterId)))];

    private QuestChapterView ViewOf(Player player, long masterQuestChapterId) =>
        player.QuestChapterAt(masterQuestChapterId).ToView(masterDataProvider.GetQuestChapter(masterQuestChapterId));

    public Task<StaminaRecoveryOutcome> RecoverStaminaAsync(UserId userId, StaminaRecovery recovery) =>
        playerChanges.ApplyAsync(userId, player => player.RecoverStamina(recovery, masterDataProvider, timeProvider.GetUtcNow()));
}
