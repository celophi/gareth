using Gareth.Services;
using Gareth.Shared;

namespace Gareth.Tests.Pages;

public sealed class StubGarethApiClient : IGarethApiClient
{
    public Func<Task<ServerStatus>> Status { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<Task<IReadOnlyList<AccountSummary>>> Accounts { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<long, Task<AccountBalanceSummary>> Account { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<long, Task<PlayerTransferPackage>> ExportPlayer { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<long, AccountPlayerImportRequest, Task<AccountPlayerImportSummary>> ImportPlayer { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, AccountBalanceChange, Task<AccountBalanceSummary>> SetLucre { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, AccountBalanceChange, Task<AccountBalanceSummary>> SetFreeCrystals { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, AccountBalanceChange, Task<AccountBalanceSummary>> SetSpellShards { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, AccountBalanceChange, Task<AccountBalanceSummary>> SetLoginDays { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, long, AccountBalanceChange, Task<AccountBalanceSummary>> SetEventPoints { get; init; } = (_, _, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, long, AccountBalanceChange, Task<AccountBalanceSummary>> SetTraderPoints { get; init; } = (_, _, _) => throw new HttpRequestException("Not stubbed");

    public Func<long, long, AccountBalanceChange, Task<AccountBalanceSummary>> SetInventoryItem { get; init; } = (_, _, _) => throw new HttpRequestException("Not stubbed");

    public Func<Task<IReadOnlyList<RequestLogEntry>>> Requests { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<Task<GameCalendarStatus>> Calendar { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<string, Task<GameCalendarStatus>> ChangeGameDate { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<long, Task<GameCalendarStatus>> OpenEvent { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<long, Task<GameCalendarStatus>> OpenHarvest { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<Task<GameCalendarStatus>> ReplayFromLaunch { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<Task<GiftOptions>> GiftOptions { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<long, GiftSending, Task<GiftDelivery>> SendGift { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<GiftSending, Task<GiftDelivery>> SendGiftToEveryone { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<Task<IReadOnlyList<NoticeRecord>>> Notices { get; init; } = () => throw new HttpRequestException("Not stubbed");

    public Func<NoticeChange, Task<NoticeRecord>> CreateNotice { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<string, NoticeChange, Task<NoticeRecord>> UpdateNotice { get; init; } = (_, _) => throw new HttpRequestException("Not stubbed");

    public Func<string, Task> DeleteNotice { get; init; } = _ => throw new HttpRequestException("Not stubbed");

    public Func<string, Stream, string, Task<NoticeImageUpload>> UploadNoticeImage { get; init; } = (_, _, _) => throw new HttpRequestException("Not stubbed");

    public Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Status();

    public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(CancellationToken cancellationToken = default) => Accounts();

    public Task<AccountBalanceSummary> GetAccountAsync(long userId, CancellationToken cancellationToken = default) => Account(userId);

    public Task<PlayerTransferPackage> ExportPlayerAsync(long userId, CancellationToken cancellationToken = default) => ExportPlayer(userId);

    public Task<AccountPlayerImportSummary> ImportPlayerAsync(long userId, AccountPlayerImportRequest request, CancellationToken cancellationToken = default) =>
        ImportPlayer(userId, request);

    public Task<AccountBalanceSummary> SetLucreAsync(long userId, AccountBalanceChange change, CancellationToken cancellationToken = default) => SetLucre(userId, change);

    public Task<AccountBalanceSummary> SetFreeCrystalsAsync(long userId, AccountBalanceChange change, CancellationToken cancellationToken = default) => SetFreeCrystals(userId, change);

    public Task<AccountBalanceSummary> SetSpellShardsAsync(long userId, AccountBalanceChange change, CancellationToken cancellationToken = default) => SetSpellShards(userId, change);

    public Task<AccountBalanceSummary> SetLoginDaysAsync(long userId, AccountBalanceChange change, CancellationToken cancellationToken = default) => SetLoginDays(userId, change);

    public Task<AccountBalanceSummary> SetEventPointsAsync(long userId, long masterPointId, AccountBalanceChange change, CancellationToken cancellationToken = default) =>
        SetEventPoints(userId, masterPointId, change);

    public Task<AccountBalanceSummary> SetTraderPointsAsync(long userId, long masterLotteryPointItemId, AccountBalanceChange change, CancellationToken cancellationToken = default) =>
        SetTraderPoints(userId, masterLotteryPointItemId, change);

    public Task<AccountBalanceSummary> SetInventoryItemAsync(long userId, long masterItemId, AccountBalanceChange change, CancellationToken cancellationToken = default) =>
        SetInventoryItem(userId, masterItemId, change);

    public Task<IReadOnlyList<RequestLogEntry>> ListRequestsAsync(int count, CancellationToken cancellationToken = default) => Requests();

    public Task<GameCalendarStatus> GetCalendarAsync(CancellationToken cancellationToken = default) => Calendar();

    public Task<GameCalendarStatus> ChangeGameDateAsync(string gameDate, CancellationToken cancellationToken = default) => ChangeGameDate(gameDate);

    public Task<GameCalendarStatus> OpenEventAsync(long masterQuestEpisodeId, CancellationToken cancellationToken = default) => OpenEvent(masterQuestEpisodeId);

    public Task<GameCalendarStatus> OpenHarvestAsync(long masterLotteryShopId, CancellationToken cancellationToken = default) => OpenHarvest(masterLotteryShopId);

    public Task<GameCalendarStatus> ReplayFromLaunchAsync(CancellationToken cancellationToken = default) => ReplayFromLaunch();

    public Task<GiftOptions> ListGiftOptionsAsync(CancellationToken cancellationToken = default) => GiftOptions();

    public Task<GiftDelivery> SendGiftAsync(long userId, GiftSending gift, CancellationToken cancellationToken = default) => SendGift(userId, gift);

    public Task<GiftDelivery> SendGiftToEveryoneAsync(GiftSending gift, CancellationToken cancellationToken = default) => SendGiftToEveryone(gift);

    public Task<IReadOnlyList<NoticeRecord>> ListNoticesAsync(CancellationToken cancellationToken = default) => Notices();

    public Task<NoticeRecord> CreateNoticeAsync(NoticeChange notice, CancellationToken cancellationToken = default) => CreateNotice(notice);

    public Task<NoticeRecord> UpdateNoticeAsync(string id, NoticeChange notice, CancellationToken cancellationToken = default) => UpdateNotice(id, notice);

    public Task DeleteNoticeAsync(string id, CancellationToken cancellationToken = default) => DeleteNotice(id);

    public Task<NoticeImageUpload> UploadNoticeImageAsync(string id, Stream image, string contentType, CancellationToken cancellationToken = default) => UploadNoticeImage(id, image, contentType);
}
