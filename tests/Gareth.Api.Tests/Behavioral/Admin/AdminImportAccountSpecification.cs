using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public class AdminImportAccountSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private string _adminKey = Defaults.AdminKey;
    private AccountDataModel? _accountByUuid;
    private AccountDataModel? _accountByNumber;

    private readonly TestImportAccountRequestViewModel _request = new()
    {
        Uuid = Defaults.Uuid,
        AccountNumber = Defaults.AccountNumber,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Defaults.DevicePublicKey,
    };

    public AdminImportAccountSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _accountByUuid);
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _accountByNumber);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin import account should return the x_uid and uuid of the imported account")]
    public async Task Test1()
    {
        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the account's x_uid and uuid");
        await response.ShouldBeOkWithResponseAsync(new TestImportedAccountSummary { XUid = Defaults.XUid, Uuid = Defaults.Uuid });
    }

    [Fact(DisplayName = "Admin import account should store the account with its number, device and key, and reserve the number")]
    public async Task Test2()
    {
        When("I import an account");
        await ImportAsync();

        Then("I expect the account number to have been reserved");
        _gameDatabaseProviderMock.Verify(a => a.SetAccountNumberFloorAsync(Defaults.AccountNumber), Times.Once());

        Then("I expect the account to have been stored");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertAccountAsync(ItShould.Be(new AccountDataModel
            {
                Number = Defaults.AccountNumber,
                Uuid = Defaults.Uuid,
                DeviceId = Defaults.DeviceId,
                DevicePublicKey = Defaults.DevicePublicKey,
                RegisteredAt = Defaults.UtcNowUnixSeconds,
            })),
            Times.Once());
    }

    [Fact(DisplayName = "Admin import account should store a placeholder device when the import names none")]
    public async Task Test3()
    {
        Given("the import has no device id");
        _request.DeviceId = null;

        When("I import an account");
        await ImportAsync();

        Then("I expect the placeholder device to have been stored");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertAccountAsync(It.Is<AccountDataModel>(account => account.DeviceId == "imported")),
            Times.Once());
    }

    [Theory(DisplayName = "Admin import account should return bad request and store nothing when the device public key ")]
    [InlineData("is missing", null)]
    [InlineData("is blank", " ")]
    [InlineData("cannot be read", "not a key")]
    public async Task Test4(string _, string? devicePublicKey)
    {
        Given("the import has no usable device public key");
        _request.DevicePublicKey = devicePublicKey;

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ImportInvalid",
            "The import must name an account number, a uuid and the device's public key.",
            "The import needs the device's RSA public key in PEM form. Without it the server cannot check the device's requests.");

        Then("I expect nothing to have been stored");
        _gameDatabaseProviderMock.Verify(a => a.InsertAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account should return the existing account and store nothing when the uuid was imported before")]
    public async Task Test5()
    {
        Given("an account already has the uuid");
        _accountByUuid = new AccountDataModel
        {
            Number = 7,
            Uuid = Defaults.Uuid,
            DeviceId = Defaults.DeviceId,
            DevicePublicKey = Defaults.DevicePublicKey,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        };

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the existing account's x_uid");
        await response.ShouldBeOkWithResponseAsync(new TestImportedAccountSummary { XUid = "1000000000000007", Uuid = Defaults.Uuid });

        Then("I expect nothing to have been stored");
        _gameDatabaseProviderMock.Verify(a => a.InsertAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin import account should return bad request when the account number ")]
    [InlineData("is missing", null)]
    [InlineData("is zero", 0L)]
    [InlineData("is negative", -1L)]
    public async Task Test6(string _, long? accountNumber)
    {
        Given("the import has no usable account number");
        _request.AccountNumber = accountNumber;

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ImportInvalid",
            "The import must name an account number, a uuid and the device's public key.",
            "The import needs the account number the uuid was issued with.");
    }

    [Fact(DisplayName = "Admin import account should return bad request and store nothing when another uuid owns the account number")]
    public async Task Test7()
    {
        Given("another account has the number");
        _accountByNumber = new AccountDataModel
        {
            Number = Defaults.AccountNumber,
            Uuid = "b2c3d4e5f60718293a4b5c6d7e8f90a1",
            DeviceId = "another-device",
            DevicePublicKey = Defaults.DevicePublicKey,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        };

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ImportInvalid",
            "The import must name an account number, a uuid and the device's public key.",
            "Account number 1 already belongs to another uuid.");

        Then("I expect nothing to have been reserved or stored");
        _gameDatabaseProviderMock.Verify(a => a.SetAccountNumberFloorAsync(It.IsAny<long>()), Times.Never());
        _gameDatabaseProviderMock.Verify(a => a.InsertAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account should return bad request when the import has no uuid")]
    public async Task Test8()
    {
        Given("the import has no uuid");
        _request.Uuid = null;

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RequestorMissing",
            "The request does not name an account. The OAuth header must carry xoauth_requestor_id.");
    }

    [Fact(DisplayName = "Admin import account should return unauthorized and touch no account when the admin key is wrong")]
    public async Task Test9()
    {
        Given("the admin key is wrong");
        _adminKey = "wrong-key";

        When("I import an account");
        var response = await ImportAsync();

        Then("I expect unauthorized and no account read");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.Verify(a => a.GetAccountByUuidAsync(It.IsAny<string>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> ImportAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/admin/imports")
        {
            Content = JsonContent.Create(_request),
        };
        request.Headers.Add("X-Admin-Key", _adminKey);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
