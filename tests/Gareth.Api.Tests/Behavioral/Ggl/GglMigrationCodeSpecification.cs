using System.Net;
using System.Text;
using System.Text.Json;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglMigrationCodeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Code = "DCBAFEHGJKLM";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public GglMigrationCodeSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Ggl migration code should issue a code for the account that signed the request")]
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

    [Theory(DisplayName = "Ggl migration code should ")]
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

    [Fact(DisplayName = "Ggl migration code should answer a GGL failure when the request is not signed by the account")]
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

    [Theory(DisplayName = "Ggl migration code should accept a signature that covers the query ")]
    [InlineData("as part of the address", true)]
    [InlineData("as parameters", false)]
    public async Task Test4(string _, bool queryInUrl)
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
