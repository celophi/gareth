using System.Globalization;
using System.Net;
using Gareth.Infrastructure.Providers.Database;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Limits;

public sealed class AssetLimitsSpecification : IDisposable
{
    private const string Player = "203.0.113.9";
    private const string OtherPlayer = "203.0.113.10";
    private const string Bundle = "notices.bundle";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"gareth-asset-limits-{Guid.NewGuid():N}");
    private DateTimeOffset _now = new(2026, 12, 22, 18, 0, 0, TimeSpan.Zero);
    private BehavioralTestContext<Program>? _context;

    public void Dispose()
    {
        _context?.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Fact(DisplayName = "Asset limits should serve an asset whole when its address has not reached today's limit")]
    public async Task Test1()
    {
        Given("a limit of 1 MB of assets a day, and a 1.5 MB bundle");
        Start(assetMegabytesPerDay: 1);

        When("one address downloads it at 6 pm UTC");
        var first = await GetAsync(Player);

        Then("I expect it served whole");
        first.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Asset limits should refuse an asset with 503 and say to retry at midnight UTC when its address had today's limit")]
    public async Task Test2()
    {
        Given("a limit of 1 MB of assets a day, and a 1.5 MB bundle one address downloaded at 6 pm UTC");
        Start(assetMegabytesPerDay: 1);
        await GetAsync(Player);

        When("the address downloads it again");
        var second = await GetAsync(Player);

        Then("I expect it refused until midnight UTC, 6 hours away");
        second.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
        int.Parse(second.Response.Headers.RetryAfter.ToString(), CultureInfo.InvariantCulture).Should().Be(6 * 60 * 60);
    }

    [Fact(DisplayName = "Asset limits should count each address on its own")]
    public async Task Test3()
    {
        Given("a limit of 1 MB of assets a day, used up by one address");
        Start(assetMegabytesPerDay: 1);
        await GetAsync(Player);

        When("another address downloads the bundle");
        var context = await GetAsync(OtherPlayer);

        Then("I expect it served");
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Asset limits should serve an address again when the UTC day changes")]
    public async Task Test4()
    {
        Given("a limit of 1 MB of assets a day, used up by one address");
        Start(assetMegabytesPerDay: 1);
        await GetAsync(Player);

        When("it downloads the bundle again after midnight UTC");
        _now = _now.AddHours(6);
        var context = await GetAsync(Player);

        Then("I expect it served");
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Asset limits should refuse nothing when the limit is 0")]
    public async Task Test5()
    {
        Given("an asset limit of 0, and one address that downloaded the bundle 4 times");
        Start(assetMegabytesPerDay: 0);
        var statuses = new List<int>();
        for (var download = 0; download < 4; download++)
        {
            statuses.Add((await GetAsync(Player)).Response.StatusCode);
        }

        When("the address downloads it a fifth time");
        var fifth = await GetAsync(Player);

        Then("I expect every one served");
        statuses.Append(fifth.Response.StatusCode).Should().AllBeEquivalentTo((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Asset limits should count a notice's images with the other downloads")]
    public async Task Test6()
    {
        Given("a limit of 1 MB of assets a day, used up by one address, and an active notice with an image");
        Start(assetMegabytesPerDay: 1);
        var database = _context!.Mock<IGameDatabaseProvider>();
        database.SetUpNotice(TestNotices.Notice, TestNotices.ImageId);
        database.Setup(a => a.GetNoticeImageAsync(TestNotices.NoticeId, TestNotices.ImageId, It.IsAny<CancellationToken>())).ReturnsAsync(TestNotices.Image());
        await GetAsync(Player);

        When("the address asks for the image");
        var image = await GetAsync(Player, TestNotices.ImageUrl);

        Then("I expect it refused until midnight UTC, and served to another address");
        image.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
        (await GetAsync(OtherPlayer, TestNotices.ImageUrl)).Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    #region Helpers

    private void Start(int assetMegabytesPerDay)
    {
        var cdn = Path.Combine(_root, "cdn");
        Directory.CreateDirectory(cdn);
        File.WriteAllBytes(Path.Combine(cdn, Bundle), new byte[1_500_000]);
        Directory.CreateDirectory(Path.Combine(_root, "assetpacks"));

        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Cdn:Directory"] = cdn;
        arguments["Cdn:ApkPackDirectory"] = Path.Combine(_root, "assetpacks");
        arguments["Limits:AssetMegabytesPerDay"] = assetMegabytesPerDay;
        _context = new BehavioralTestContext<Program>(arguments);
        _context.Mock<TimeProvider>().Setup(a => a.GetUtcNow()).Returns(() => _now);
    }

    private Task<HttpContext> GetAsync(string from, string path = $"/assets/{Bundle}") =>
        _context!.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = path;
            context.Connection.RemoteIpAddress = IPAddress.Parse(from);
        });

    #endregion
}
