using System.Net.Http.Json;
using System.Text;
using Gareth.Api.Tests.TestModels.Ggl;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglInitializeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IGuidProvider> _guidProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly TestGglInitializeRequestViewModel _request = new()
    {
        DeviceId = Defaults.DeviceId,
        Token = Defaults.DevicePublicKey,
    };

    public GglInitializeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.NextAccountNumberAsync())
            .ReturnsAsync(() => Defaults.AccountNumber);

        _guidProviderMock = webApplicationFactory.Mock<IGuidProvider>();
        _guidProviderMock
            .Setup(a => a.NewGuid())
            .Returns(() => Defaults.AccountGuid);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl initialize should return the uuid of the new account")]
    public async Task Test1()
    {
        When("I initialize a device");
        var response = await InitializeAsync("/v1.0/auth/initialize", _request);

        Then("I expect the response to be ok with the following uuid");
        await response.ShouldBeOkWithResponseAsync(new TestGglUuidResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90",
        });
    }

    [Fact(DisplayName = "Ggl initialize should store the new account with the device public key")]
    public async Task Test2()
    {
        When("I initialize a device");
        await InitializeAsync("/v1.0/auth/initialize", _request);

        Then("I expect the following account to have been stored in the database");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertAccountAsync(ItShould.Be(new AccountDataModel
            {
                Number = 1,
                Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90",
                DeviceId = Defaults.DeviceId,
                DevicePublicKey = Defaults.DevicePublicKey,
                RegisteredAt = Defaults.UtcNowUnixSeconds,
            })),
            Times.Once());
    }

    [Theory(DisplayName = "Ggl initialize should return bad request when the device public key ")]
    [InlineData("is missing", null)]
    [InlineData("is empty", "")]
    [InlineData("is blank", "   ")]
    public async Task Test3(string _, string? token)
    {
        Given("the device public key is invalid");
        _request.Token = token;

        When("I initialize a device");
        var response = await InitializeAsync("/v1.0/auth/initialize", _request);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "DevicePublicKeyMissing",
            "The device public key is missing. Initialize must send the device's RSA public key as the token.");
    }

    [Theory(DisplayName = "Ggl initialize should return bad request and store no account when the device public key ")]
    [InlineData("is not PEM", "not a key")]
    [InlineData("is PEM without a key in it", "-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----\n")]
    public async Task Test4(string _, string token)
    {
        Given("the device public key cannot be read");
        _request.Token = token;

        When("I initialize a device");
        var response = await InitializeAsync("/v1.0/auth/initialize", _request);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "DevicePublicKeyInvalid",
            "The device public key cannot be read. It must be an RSA public key in PEM form.");

        Then("I expect no account to have been stored in the database");
        _gameDatabaseProviderMock.Verify(a => a.InsertAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Ggl initialize should not store an account when the device public key is missing")]
    public async Task Test5()
    {
        Given("the device public key is missing");
        _request.Token = null;

        When("I initialize a device");
        await InitializeAsync("/v1.0/auth/initialize", _request);

        Then("I expect no account to have been stored in the database");
        _gameDatabaseProviderMock.Verify(a => a.InsertAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());

        Then("I expect no account number to have been used up");
        _gameDatabaseProviderMock.Verify(a => a.NextAccountNumberAsync(), Times.Never());
    }

    [Fact(DisplayName = "Ggl initialize should answer when the patched client pads the path with slashes")]
    public async Task Test6()
    {
        When("I initialize a device through a slash padded path");
        var response = await InitializeAsync(_httpClient.SlashPadded("/v1.0/auth/initialize"), _request);

        Then("I expect the response to be ok");
        response.ShouldBeOk();
    }

    [Fact(DisplayName = "Ggl initialize should return bad request when the body is not json")]
    public async Task Test7()
    {
        When("I initialize a device with a body that is not json");
        var response = await _httpClient.PostAsync("/v1.0/auth/initialize", new StringContent("device_id=1", Encoding.UTF8, "text/plain"), TestContext.Current.CancellationToken);

        Then("I expect a bad request whose problem says the body could not be read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
    }

    #region Helpers

    private Task<HttpResponseMessage> InitializeAsync(string path, TestGglInitializeRequestViewModel request) =>
        _httpClient.PostAsJsonAsync(path, request);

    #endregion
}
