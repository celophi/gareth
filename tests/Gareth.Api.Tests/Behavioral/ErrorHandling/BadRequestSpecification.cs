using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.ErrorHandling;

public sealed class BadRequestSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context;
    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    public BadRequestSpecification()
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["environment"] = "Production";
        _context = new BehavioralTestContext<Program>(arguments);

        var database = _gameDatabaseProviderMock = _context.Mock<IGameDatabaseProvider>();
        database.Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>())).ReturnsAsync(() => TestDevice.Account);
        database.Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => new PlayerDataModel { Number = Defaults.AccountNumber, RegisteredAt = Defaults.RegisteredAtUnixSeconds });

        _context.Mock<IMasterDataProvider>();
        _context.Mock<IResponseSigningProvider>()
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);
        _context.Mock<TimeProvider>()
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "A server in production should answer a request it cannot read with a problem that says so")]
    public async Task Test1()
    {
        Given("a server in production, and a request whose abyss id is not a number");
        var request = GameHttpRequest.Signed("/api/abyss/start", new { MasterAbyssId = "not a number", Hdr = Defaults.Hdr }, Defaults.PlayerId);

        When("I send it");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect a bad request whose problem says the body could not be read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
    }

    [Theory(DisplayName = "A server should refuse a request with a missing entry in a list that needs every entry: ")]
    [InlineData("a character id", "/api/character/sell")]
    [InlineData("a gem to equip", "/api/memorygem/equip")]
    [InlineData("a tutorial", "/api/tutorial/sets")]
    public async Task Test2(string _, string path)
    {
        Given("a request with a missing entry in such a list");
        object payload = path switch
        {
            "/api/character/sell" => new { CharacterIds = new string?[] { "c00000001", null }, Hdr = Defaults.Hdr },
            "/api/memorygem/equip" => new { Characters = Array.Empty<object>(), MemoryGems = new object?[] { null }, Hdr = Defaults.Hdr },
            _ => new { Tutorials = new object?[] { null }, Hdr = Defaults.Hdr },
        };

        When("I send it");
        var response = await _httpClient.PostGameAsync(path, payload, Defaults.PlayerId);

        Then("I expect a bad request whose problem says the body could not be read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
    }

    [Theory(DisplayName = "A server should refuse a request body the game protocol cannot read: ")]
    [InlineData("not a packed game body", "not packed")]
    [InlineData("a packed JSON null", null)]
    public async Task Test3(string _, string? text)
    {
        Given("a lottery draw whose body the game protocol cannot read");
        var body = text is null
            ? Gareth.Api.Protocol.GameBodyCodec.Pack("null"u8.ToArray())
            : System.Text.Encoding.UTF8.GetBytes(text);
        var request = GameHttpRequest.Signed("/api/lottery/draw", body, Defaults.PlayerId);

        When("I send it");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect a bad request whose problem says the body could not be read, and no player lookup");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }
}
