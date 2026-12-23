using System.Net;
using System.Text;
using System.Text.Json;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglMigrationVerifySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Password = "mVGZwWJL";
    private const string Code = "DCBAFEHGJKLM";
    private const string Token = "0f0e0d0c0b0a09080706050403020100";
    private const string NewUuid = "11111111222233334444555555555555";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");
    private static readonly Guid TokenGuid = new("0f0e0d0c-0b0a-0908-0706-050403020100");
    private static readonly Guid UuidGuid = new("11111111-2222-3333-4444-555555555555");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public GglMigrationVerifySpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Ggl migration verify should give a token, a new uuid, the player's x_uid and top-level gems for the right code and password")]
    public async Task Test1()
    {
        Given("a code with a password");
        _transfer = WithPassword();
        _guids.Clear();
        _guids.Enqueue(TokenGuid);
        _guids.Enqueue(UuidGuid);

        When("I verify the code on the new phone");
        var response = await PostAsync("/v1.0/migration/code/verify", $$"""{"migration_code":" {{Code.ToLowerInvariant()}} ","migration_password":"{{Password}}"}""");

        Then("I expect the transfer details");
        var body = await OkJsonAsync(response);
        body.GetProperty("migration_token").GetString().Should().Be(Token);
        body.GetProperty("src_uuid").GetString().Should().Be(NewUuid);
        body.GetProperty("src_x_uid").GetString().Should().Be(Defaults.XUid);
        body.GetProperty("balance_charge_gem").GetInt64().Should().Be(0);
        body.GetProperty("balance_free_gem").GetInt64().Should().Be(300);
        body.GetProperty("balance_total_gem").GetInt64().Should().Be(300);

        Then("I expect the verification kept");
        _gameDatabaseProviderMock.Verify(
            a => a.SaveDataTransferAsync(It.Is<DataTransferDataModel>(saved =>
                saved.Token == Token && saved.TransferUuid == NewUuid && saved.VerifiedAt == Defaults.UtcNow.ToUnixTimeSeconds())),
            Times.Once());
    }

    [Theory(DisplayName = "Ggl migration verify should refuse ")]
    [InlineData("an unknown code", "UNKNOWNCODE1", Password, 0, 7002, "No account has this transfer code.")]
    [InlineData("a wrong password", Code, "wrong", 0, 7004, "The transfer password does not match.")]
    [InlineData("a code locked by wrong passwords", Code, Password, 5, 7005, "This transfer code is locked after too many wrong passwords. Issue a new code on the old device.")]
    public async Task Test2(string _, string code, string password, int failedTries, int expectedCode, string message)
    {
        Given("a code with a password");
        _transfer = WithPassword() with { FailedTries = failedTries };

        When("I verify the code");
        var response = await PostAsync("/v1.0/migration/code/verify", $$"""{"migration_code":"{{code}}","migration_password":"{{password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, expectedCode, message);
    }

    [Fact(DisplayName = "Ggl migration verify should refuse a code with no password")]
    public async Task Test3()
    {
        Given("a code with no password");
        _transfer = Issued();

        When("I verify the code");
        var response = await PostAsync("/v1.0/migration/code/verify", $$"""{"migration_code":"{{Code}}","migration_password":"{{Password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 7003, "This transfer code has no password yet. Set one on the old device first.");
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
