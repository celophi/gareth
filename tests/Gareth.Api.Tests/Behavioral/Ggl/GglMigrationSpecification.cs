using System.Net;
using System.Text;
using System.Text.Json;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglMigrationSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Password = "mVGZwWJL";
    private const string Code = "DCBAFEHGJKLM";
    private const string Token = "0f0e0d0c0b0a09080706050403020100";
    private const string NewUuid = "11111111222233334444555555555555";
    private const string NewDeviceId = "new-phone";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");
    private static readonly Guid UuidGuid = new("11111111-2222-3333-4444-555555555555");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public GglMigrationSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetDataTransferByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => number == Defaults.AccountNumber ? _transfer : null);
        _gameDatabaseProviderMock
            .Setup(a => a.GetDataTransferByCodeAsync(It.IsAny<string>()))
            .ReturnsAsync((string code) => code == _transfer?.Code ? _transfer : null);
        _gameDatabaseProviderMock
            .Setup(a => a.GetDataTransferByTokenAsync(It.IsAny<string>()))
            .ReturnsAsync((string token) => token == _transfer?.Token ? _transfer : null);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => new PlayerDataModel
            {
                Number = number,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                Name = "Quilto",
                Gems = 300,
            });

        webApplicationFactory.Mock<IGuidProvider>()
            .Setup(a => a.NewGuid())
            .Returns(() => _guids.Count > 0 ? _guids.Dequeue() : CodeSeed);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl migration should move the account to the new phone's key and device, and use up the code")]
    public async Task Test1()
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());

        When("I confirm the transfer on the new phone");
        var response = await PostAsync("/v1.0/migration", MigrationBody(Token, NewUuid, Defaults.DevicePublicKey));

        Then("I expect the transfer accepted");
        (await OkJsonAsync(response)).GetProperty("result").GetString().Should().Be("OK");

        Then("I expect the account to carry the new uuid, device and key");
        var transferred = TestDevice.Account with { Uuid = NewUuid, DeviceId = NewDeviceId, DevicePublicKey = Defaults.DevicePublicKey };
        _gameDatabaseProviderMock.Verify(a => a.ReplaceAccountAsync(ItShould.Be(transferred)), Times.Once());

        Then("I expect the code used up");
        _gameDatabaseProviderMock.Verify(a => a.DeleteDataTransferAsync(Defaults.AccountNumber), Times.Once());
    }

    [Fact(DisplayName = "Ggl migration should give the player a new account when the old device was unlinked from it")]
    public async Task Test2()
    {
        Given("a verified code for a player whose device was moved away by a delete");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());
        _gameDatabaseProviderMock.Setup(a => a.GetAccountByNumberAsync(Defaults.AccountNumber)).ReturnsAsync((AccountDataModel?)null);

        When("I confirm the transfer on the new phone");
        var response = await PostAsync("/v1.0/migration", MigrationBody(Token, NewUuid, Defaults.DevicePublicKey));

        Then("I expect a new account for the player's number");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var registered = new AccountDataModel
        {
            Number = Defaults.AccountNumber,
            Uuid = NewUuid,
            DeviceId = NewDeviceId,
            DevicePublicKey = Defaults.DevicePublicKey,
            RegisteredAt = Defaults.UtcNow.ToUnixTimeSeconds(),
        };
        _gameDatabaseProviderMock.Verify(a => a.ReplaceAccountAsync(ItShould.Be(registered)), Times.Once());
    }

    [Theory(DisplayName = "Ggl migration should refuse ")]
    [InlineData("another token", "another", NewUuid, 0, 8002, "The transfer token does not match a verified transfer code.")]
    [InlineData("another uuid", Token, Defaults.Uuid, 0, 8002, "The transfer token does not match a verified transfer code.")]
    [InlineData("a verify from an hour ago", Token, NewUuid, 3600, 8003, "The transfer was verified too long ago. Enter the code again.")]
    public async Task Test3(string _, string token, string uuid, int secondsAgo, int code, string message)
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds() - secondsAgo);

        When("I confirm the transfer");
        var response = await PostAsync("/v1.0/migration", MigrationBody(token, uuid, Defaults.DevicePublicKey));

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, code, message);
        _gameDatabaseProviderMock.Verify(a => a.ReplaceAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Ggl migration should refuse a key that cannot check signatures")]
    public async Task Test4()
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());

        When("I confirm the transfer with a broken key");
        var response = await PostAsync("/v1.0/migration", MigrationBody(Token, NewUuid, "not a key"));

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 8001, "The device public key cannot be read. It must be an RSA public key in PEM form.");
    }

    #region Helpers

    private static DataTransferDataModel Issued() => new()
    {
        Number = Defaults.AccountNumber,
        Code = Code,
        IssuedAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private static DataTransferDataModel WithPassword() => Issued() with
    {
        PasswordHash = DataTransfer.Issue(AccountNumber.From(Defaults.AccountNumber), CodeSeed, Defaults.UtcNow)
            .WithPassword(Password, UuidGuid).PasswordHash,
    };

    private static DataTransferDataModel Verified(long verifiedAt) => WithPassword() with
    {
        Token = Token,
        TransferUuid = NewUuid,
        VerifiedAt = verifiedAt,
    };

    private static string MigrationBody(string token, string uuid, string publicKey) =>
        JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["migration_token"] = token,
            ["src_uuid"] = uuid,
            ["device_id"] = NewDeviceId,
            ["token"] = publicKey,
        });

    private Task<HttpResponseMessage> PostAsync(string path, string body) =>
        _httpClient.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8, "application/json") },
            TestContext.Current.CancellationToken);

    private static async Task<JsonElement> OkJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK, content);

        return JsonDocument.Parse(content).RootElement;
    }

    private static async Task ShouldBeGglFailureAsync(HttpResponseMessage response, int code, string message)
    {
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, content);

        var body = JsonDocument.Parse(content).RootElement;
        body.GetProperty("code").GetInt32().Should().Be(code);
        body.GetProperty("message").GetString().Should().Be(message);
    }

    #endregion
}
