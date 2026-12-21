using System.Net;
using System.Text;
using System.Text.Json;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class MigrationSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Password = "mVGZwWJL";
    private const string Code = "DCBAFEHGJKLM";
    private const string Token = "0f0e0d0c0b0a09080706050403020100";
    private const string NewUuid = "11111111222233334444555555555555";
    private const string NewDeviceId = "new-phone";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");
    private static readonly Guid TokenGuid = new("0f0e0d0c-0b0a-0908-0706-050403020100");
    private static readonly Guid UuidGuid = new("11111111-2222-3333-4444-555555555555");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public MigrationSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Migration code should issue a code for the account that signed the request")]
    public async Task Test1()
    {
        When("I ask for a transfer code");
        var response = await SendSignedAsync(HttpMethod.Get, "/v1.0/migration/code?renew=0");

        Then("I expect the code the guid picks");
        var body = await OkJsonAsync(response);
        body.GetProperty("result").GetString().Should().Be("OK");
        body.GetProperty("migration_code").GetString().Should().Be(Code);

        Then("I expect the code kept for the account");
        _gameDatabaseProviderMock.Verify(
            a => a.SaveDataTransferAsync(It.Is<DataTransferDataModel>(saved => saved.Number == Defaults.AccountNumber && saved.Code == Code)),
            Times.Once());
    }

    [Theory(DisplayName = "Migration code should ")]
    [InlineData("give the issued code again when not renewing", "0", "ISSUEDCODE12")]
    [InlineData("issue a new code when renewing", "1", Code)]
    public async Task Test2(string _, string renew, string expected)
    {
        Given("a code already issued");
        _transfer = Issued() with { Code = "ISSUEDCODE12" };

        When("I ask for a transfer code");
        var response = await SendSignedAsync(HttpMethod.Get, $"/v1.0/migration/code?renew={renew}");

        Then("I expect the expected code");
        (await OkJsonAsync(response)).GetProperty("migration_code").GetString().Should().Be(expected);
    }

    [Fact(DisplayName = "Migration code should answer a GGL failure when the request is not signed by the account")]
    public async Task Test3()
    {
        Given("a request with no signature");
        var request = new HttpRequestMessage(HttpMethod.Get, "/v1.0/migration/code?renew=0");
        request.Headers.TryAddWithoutValidation("Authorization", Defaults.Authorization);

        When("I ask for a transfer code");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 8001, "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "Migration password register should keep a hash of the password for the issued code")]
    public async Task Test4()
    {
        Given("a code already issued");
        _transfer = Issued();

        When("I register a password");
        var response = await SendSignedAsync(HttpMethod.Post, "/v1.0/migration/password/register", $$"""{"migration_password":"{{Password}}"}""");

        Then("I expect the password accepted");
        (await OkJsonAsync(response)).GetProperty("result").GetString().Should().Be("OK");

        Then("I expect a hash kept, not the password");
        _gameDatabaseProviderMock.Verify(
            a => a.SaveDataTransferAsync(It.Is<DataTransferDataModel>(saved =>
                saved.Code == Code && saved.PasswordHash != null && !saved.PasswordHash.Contains(Password, StringComparison.Ordinal))),
            Times.Once());
    }

    [Theory(DisplayName = "Migration password register should refuse ")]
    [InlineData("an account with no code", false, Password, 6002, "This account has no transfer code. Issue one before setting its password.")]
    [InlineData("an empty password", true, "", 6001, "The transfer password is empty.")]
    public async Task Test5(string _, bool issued, string password, int code, string message)
    {
        Given("a code issued or not");
        _transfer = issued ? Issued() : null;

        When("I register a password");
        var response = await SendSignedAsync(HttpMethod.Post, "/v1.0/migration/password/register", $$"""{"migration_password":"{{password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, code, message);
    }

    [Fact(DisplayName = "Migration verify should give a token, a new uuid, the player's x_uid and top-level gems for the right code and password")]
    public async Task Test6()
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

    [Theory(DisplayName = "Migration verify should refuse ")]
    [InlineData("an unknown code", "UNKNOWNCODE1", Password, 0, 7002, "No account has this transfer code.")]
    [InlineData("a wrong password", Code, "wrong", 0, 7004, "The transfer password does not match.")]
    [InlineData("a code locked by wrong passwords", Code, Password, 5, 7005, "This transfer code is locked after too many wrong passwords. Issue a new code on the old device.")]
    public async Task Test7(string _, string code, string password, int failedTries, int expectedCode, string message)
    {
        Given("a code with a password");
        _transfer = WithPassword() with { FailedTries = failedTries };

        When("I verify the code");
        var response = await PostAsync("/v1.0/migration/code/verify", $$"""{"migration_code":"{{code}}","migration_password":"{{password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, expectedCode, message);
    }

    [Fact(DisplayName = "Migration verify should refuse a code with no password")]
    public async Task Test8()
    {
        Given("a code with no password");
        _transfer = Issued();

        When("I verify the code");
        var response = await PostAsync("/v1.0/migration/code/verify", $$"""{"migration_code":"{{Code}}","migration_password":"{{Password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 7003, "This transfer code has no password yet. Set one on the old device first.");
    }

    [Fact(DisplayName = "Migration should move the account to the new phone's key and device, and use up the code")]
    public async Task Test9()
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

    [Fact(DisplayName = "Migration should give the player a new account when the old device was unlinked from it")]
    public async Task Test10()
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

    [Theory(DisplayName = "Migration should refuse ")]
    [InlineData("another token", "another", NewUuid, 0, 8002, "The transfer token does not match a verified transfer code.")]
    [InlineData("another uuid", Token, Defaults.Uuid, 0, 8002, "The transfer token does not match a verified transfer code.")]
    [InlineData("a verify from an hour ago", Token, NewUuid, 3600, 8003, "The transfer was verified too long ago. Enter the code again.")]
    public async Task Test11(string _, string token, string uuid, int secondsAgo, int code, string message)
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds() - secondsAgo);

        When("I confirm the transfer");
        var response = await PostAsync("/v1.0/migration", MigrationBody(token, uuid, Defaults.DevicePublicKey));

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, code, message);
        _gameDatabaseProviderMock.Verify(a => a.ReplaceAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Migration should refuse a key that cannot check signatures")]
    public async Task Test12()
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());

        When("I confirm the transfer with a broken key");
        var response = await PostAsync("/v1.0/migration", MigrationBody(Token, NewUuid, "not a key"));

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 8001, "The device public key cannot be read. It must be an RSA public key in PEM form.");
    }

    [Fact(DisplayName = "Migration name gets should name the player of a recently verified code, whatever key signed it")]
    public async Task Test13()
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());

        When("the new phone asks the player's name, signed with its own key");
        var request = GameHttpRequest.Signed("/api/migration/name/gets", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.XUid);
        request.ReplaceHeader("x-signature", "s-none");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the player's name and user id");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("code").GetInt32().Should().Be(0);
        body.GetProperty("name").GetString().Should().Be("Quilto");
        body.GetProperty("userId").GetInt64().Should().Be(long.Parse(Defaults.PlayerId, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory(DisplayName = "Migration name gets should refuse when the code ")]
    [InlineData("was never verified", false, 0)]
    [InlineData("was verified more than thirty minutes ago", true, 3600)]
    public async Task Test14(string _, bool verified, int secondsAgo)
    {
        Given("a code that is not verified now");
        _transfer = verified ? Verified(Defaults.UtcNow.ToUnixTimeSeconds() - secondsAgo) : WithPassword();

        When("the new phone asks the player's name");
        var response = await _httpClient.PostGameAsync(
            "/api/migration/name/gets", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.XUid);

        Then("I expect the request refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "TransferNotVerified",
            "No data transfer to this player has been verified recently.");
    }

    [Theory(DisplayName = "Migration code should accept a signature that covers the query ")]
    [InlineData("as part of the address", true)]
    [InlineData("as parameters", false)]
    public async Task Test15(string _, bool queryInUrl)
    {
        When("I ask for a transfer code");
        var request = GglHttpRequest.Signed(HttpMethod.Get, "http://localhost/v1.0/migration/code?renew=0", queryInUrl: queryInUrl);
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the code");
        (await OkJsonAsync(response)).GetProperty("migration_code").GetString().Should().Be(Code);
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

    private Task<HttpResponseMessage> SendSignedAsync(HttpMethod method, string path, string? body = null)
    {
        var bytes = Encoding.UTF8.GetBytes(body ?? string.Empty);
        var request = GglHttpRequest.Signed(method, $"http://localhost{path}", bodyHash: GglHttpRequest.BodyHashOf(bytes));
        if (body is not null)
        {
            request.Content = new ByteArrayContent(bytes);
        }

        return _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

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
