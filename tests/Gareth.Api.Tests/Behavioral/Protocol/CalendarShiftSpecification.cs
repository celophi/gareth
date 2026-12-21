using System.Globalization;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public sealed class CalendarShiftSpecification : IDisposable
{
    private const int ShiftWeeks = 236;
    private const long AbyssId = 900100000002;
    private const string RequestExpired =
        "The request is too old, or its clock is wrong. Go back to the title screen to set the game's clock again.";

    private static readonly long ShownNow = Defaults.UtcNow.AddDays(-7 * ShiftWeeks).ToUnixTimeSeconds();

    private readonly BehavioralTestContext<Program> _context;
    private readonly HttpClient _httpClient;

    public CalendarShiftSpecification()
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Calendar:ShiftWeeks"] = ShiftWeeks.ToString(CultureInfo.InvariantCulture);
        _context = new BehavioralTestContext<Program>(arguments);

        var database = _context.Mock<IGameDatabaseProvider>();
        database.Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>())).ReturnsAsync(() => TestDevice.Account);
        database.Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => new PlayerDataModel { Number = Defaults.AccountNumber, RegisteredAt = Defaults.RegisteredAtUnixSeconds });

        _context.Mock<IMasterDataProvider>()
            .Setup(a => a.FindAbyss(AbyssId))
            .Returns(new AbyssMasterInfo(AbyssId, 200000041010, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _context.Mock<IResponseSigningProvider>()
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);
        _context.Mock<TimeProvider>()
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "A shifted server should take the game's shifted clock and send every time back shifted the same number of weeks")]
    public async Task Test1()
    {
        Given("a server shifted 236 weeks back, and a request signed at the game's shifted time");
        var request = GameHttpRequest.Signed(
            "/api/abyss/start",
            new TestAbyssRequestViewModel { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr },
            Defaults.PlayerId,
            ShownNow.ToString(CultureInfo.InvariantCulture));

        When("I enter the abyss");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the server clock and the run's times shown at the shifted time, and an unset time left at zero");
        response.ShouldBeOk();
        response.Headers.GetValues("x-server-timestamp").Should().Equal(ShownNow.ToString(CultureInfo.InvariantCulture));
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("abyss").GetProperty("abyssStartedAt").GetInt64().Should().Be(ShownNow);
        json.GetProperty("abyssTicket").GetProperty("lastChallengedAt").GetInt64().Should().Be(ShownNow);
        json.GetProperty("abyssTicket").GetProperty("lastRecoveredAt").GetInt64().Should().Be(0);
    }

    [Fact(DisplayName = "A shifted server should refuse a request signed at the real time, since the game's clock is the shifted one")]
    public async Task Test2()
    {
        Given("a server shifted 236 weeks back, and a request signed at the real time");
        var request = GameHttpRequest.Signed(
            "/api/abyss/start",
            new TestAbyssRequestViewModel { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr },
            Defaults.PlayerId);

        When("I send it");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the request to have expired");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("RequestExpired", RequestExpired);
    }
}
