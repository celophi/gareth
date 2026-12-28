using System.Globalization;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Abysses;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Api.Tests.TestModels.Titles;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public sealed class GameDateSpecification : IDisposable
{
    private const int ShiftWeeks = 235;
    private const long AbyssId = 900100000002;
    private const string RealNow = "1797154200";

    private static readonly string ShownNow = Defaults.UtcNow.AddDays(-7 * ShiftWeeks).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    private static readonly string GameDate = Defaults.UtcNow.AddDays(-7 * ShiftWeeks).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _httpClient;

    private PlayerDataModel _player = new() { Number = Defaults.AccountNumber, RegisteredAt = Defaults.RegisteredAtUnixSeconds };

    public GameDateSpecification()
    {
        _databaseMock = _context.MockSignedRequests().Database;
        _databaseMock.Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>())).ReturnsAsync(() => _player);

        _context.Mock<IMasterDataProvider>().Setup(a => a.EventSchedule()).Returns([]);
        _context.Mock<IMasterDataProvider>()
            .Setup(a => a.FindAbyss(AbyssId))
            .Returns(new AbyssMasterInfo(AbyssId, 200000041010, 100, 10, 2, 5, 2, ReleaseWindow.Always));

        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "A server showing an old date should take the game's clock on that date and send every time back on it")]
    public async Task Test1()
    {
        Given("the game date changed to 235 weeks back, and a request signed at that date's time");
        await ChangeGameDateAsync();

        When("I enter the abyss");
        var response = await SendAsync("/api/abyss/start", ShownNow);

        Then("I expect the server clock and the run's times shown at the old date's time, and an unset time left at zero");
        response.ShouldBeOk();
        response.Headers.GetValues("x-server-timestamp").Should().Equal(ShownNow);
        var body = await response.ReadGameContentAsAsync<TestAbyssStartResponseViewModel>();
        body.Abyss.AbyssStartedAt.ToString(CultureInfo.InvariantCulture).Should().Be(ShownNow);
        body.AbyssTicket.LastChallengedAt.ToString(CultureInfo.InvariantCulture).Should().Be(ShownNow);
        body.AbyssTicket.LastRecoveredAt.Should().Be(0);
    }

    [Fact(DisplayName = "A server whose game date changed should send a player still on the date before back to the title screen")]
    public async Task Test2()
    {
        Given("the game date changed to 235 weeks back, and a request signed on today's date, from before the change");
        await ChangeGameDateAsync();

        When("I enter the abyss");
        var response = await SendAsync("/api/abyss/start", RealNow);

        Then("I expect the game sent to the title screen, answered on the date it is still on, so it takes the answer");
        response.Headers.GetValues("x-server-timestamp").Should().Equal(RealNow);
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GameDateChanged", "The game's date has changed. Go back to the title screen to take the new date.");
    }

    [Fact(DisplayName = "A server whose game date changed should let a battle under way finish on the date it began")]
    public async Task Test3()
    {
        Given("an abyss run under way, then the game date changed to 235 weeks back");
        _player = _player with
        {
            Abysses = [new() { MasterAbyssId = AbyssId, QuestStage = 1, IsChallenging = true, IsSectionStarted = true, ChallengeCount = 1 }],
        };
        await ChangeGameDateAsync();

        When("I retreat with a request signed on today's date, from before the change");
        var response = await SendAsync("/api/abyss/giveup", RealNow);

        Then("I expect the retreat taken, and answered on the date it began");
        response.ShouldBeOk();
        response.Headers.GetValues("x-server-timestamp").Should().Equal(RealNow);
        (await response.ReadGameContentAsAsync<TestAbyssGiveupResponseViewModel>()).Code.Should().Be(0);
    }

    [Fact(DisplayName = "A server whose game date changed should sign a player in on the new date, whatever date they come from")]
    public async Task Test4()
    {
        Given("the game date changed to 235 weeks back");
        await ChangeGameDateAsync();

        When("I start the title with a request signed on today's date, from before the change");
        var response = await _httpClient.SendAsync(
            GameHttpRequest.Signed("/api/title/start", new TestTitleStartRequestViewModel { Language = 2, Hdr = Defaults.Hdr }, Defaults.PlayerId, RealNow),
            TestContext.Current.CancellationToken);

        Then("I expect the game's clock set to the new date");
        response.ShouldBeOk();
        response.Headers.GetValues("x-server-timestamp").Should().Equal(ShownNow);
    }

    [Fact(DisplayName = "A server whose game date changed should refuse a request signed on a date it never showed")]
    public async Task Test5()
    {
        Given("the game date changed to 235 weeks back, and a request signed a hundred weeks back");
        await ChangeGameDateAsync();
        var neverShown = Defaults.UtcNow.AddDays(-700).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        When("I enter the abyss");
        var response = await SendAsync("/api/abyss/start", neverShown);

        Then("I expect the request to have expired");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RequestExpired", "The request is too old, or its clock is wrong. Go back to the title screen to set the game's clock again.");
    }

    [Fact(DisplayName = "A server whose replay reached the end should start it again at launch and send the player to the title screen")]
    public async Task Test6()
    {
        Given("a replay in its last week, which then ran out by eight days passing");
        using var replay = new HttpRequestMessage(HttpMethod.Put, "/admin/calendar/replay");
        replay.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        (await _httpClient.SendAsync(replay, TestContext.Current.CancellationToken)).ShouldBeOk();
        await ChangeGameDateAsync("2023-05-14");
        var later = Defaults.UtcNow.AddDays(8);
        _context.Mock<TimeProvider>().Setup(a => a.GetUtcNow()).Returns(later);
        var shownThen = later.AddDays(-7 * 187).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        When("I enter the abyss with a request signed on the old round's date");
        var response = await SendAsync("/api/abyss/start", shownThen);

        Then("I expect the game sent to the title screen, and the replay kept at its first week again");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GameDateChanged", "The game's date has changed. Go back to the title screen to take the new date.");
        _databaseMock.Verify(
            a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 242 && saved.IsReplaying && saved.EarlierShiftWeeks[0] == 187)), Times.Once());
    }

    private async Task ChangeGameDateAsync(string? gameDate = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/admin/calendar") { Content = JsonContent.Create(new TestGameDateChange
        {
            GameDate = gameDate ?? GameDate,
        }) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        using var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
        response.ShouldBeOk();
    }

    private Task<HttpResponseMessage> SendAsync(string path, string timestamp) =>
        _httpClient.SendAsync(
            GameHttpRequest.Signed(path, new TestAbyssRequestViewModel { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr }, Defaults.PlayerId, timestamp),
            TestContext.Current.CancellationToken);
}
