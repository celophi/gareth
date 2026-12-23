using Gareth.Application.Friends;
using Gareth.Application.Players;
using Gareth.Domain.Equipments;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;

namespace Gareth.Application.Quests;

internal class QuestService(
    IPlayerChanges playerChanges,
    IFriendService friendService,
    IMasterDataProvider masterDataProvider,
    IEquipmentLotteryService equipmentLotteryService,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : IQuestService
{
    public async Task<QuestStartOutcome> StartAsync(UserId userId, QuestStart start, bool chargesStamina)
    {
        var friends = await friendService.FriendsAmongAsync(userId, [.. start.Helpers.Select(helper => helper.Friend)]);
        var withFriends = start with { Helpers = [.. start.Helpers.Where(helper => friends.Contains(helper.Friend))] };

        return await playerChanges.ApplyAsync(userId, player =>
        {
            var now = timeProvider.GetUtcNow();
            var battle = player.StartQuest(withFriends, masterDataProvider, randomProvider, chargesStamina, now);
            var chapter = ViewOf(player, start.MasterQuestChapterId);

            return new QuestStartOutcome(
                player.StatusAt(now, masterDataProvider),
                chapter,
                player.TicketsFor(chapter.MasterQuestEpisodeId, masterDataProvider),
                battle);
        });
    }

    public Task<QuestContinueOutcome> ContinueAsync(UserId userId) =>
        playerChanges.ApplyAsync(userId, player => player.ContinueQuest(masterDataProvider, timeProvider.GetUtcNow()));

    public Task CancelAsync(UserId userId) =>
        playerChanges.ApplyAsync(userId, player => player.CancelQuest());

    public Task<QuestFinishOutcome> FinishAsync(UserId userId, QuestPlay play) =>
        playerChanges.ApplyAsync(userId, player => player.FinishQuest(play, masterDataProvider, equipmentLotteryService, timeProvider.GetUtcNow()));

    public IReadOnlyList<QuestChapterView> ChaptersOf(Player player) =>
        [.. player.QuestChapters.Select(record => record.ToView(masterDataProvider.GetQuestChapter(record.MasterQuestChapterId)))];

    public async Task<ResumableQuest?> ResumableOfAsync(Player player)
    {
        if (player.ResumableBattle is not { } battle)
        {
            return null;
        }

        return new ResumableQuest(
            battle,
            masterDataProvider.GetQuestChapter(battle.MasterQuestChapterId).MasterQuestEpisodeId,
            await friendService.HelpersOfAsync(player.UserId, battle.Helpers));
    }

    private QuestChapterView ViewOf(Player player, long masterQuestChapterId) =>
        player.QuestChapterAt(masterQuestChapterId).ToView(masterDataProvider.GetQuestChapter(masterQuestChapterId));
}
