using System.Net;
using System.Text;
using System.Text.Json;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglMigrationPasswordSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Password = "mVGZwWJL";
    private const string Code = "DCBAFEHGJKLM";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public GglMigrationPasswordSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Ggl migration password should keep a hash of the password for the issued code")]
    public async Task Test1()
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

    [Theory(DisplayName = "Ggl migration password should refuse ")]
    [InlineData("an account with no code", false, Password, 6002, "This account has no transfer code. Issue one before setting its password.")]
    [InlineData("an empty password", true, "", 6001, "The transfer password is empty.")]
    public async Task Test2(string _, bool issued, string password, int code, string message)
    {
        Given("a code issued or not");
        _transfer = issued ? Issued() : null;

        When("I register a password");
        var response = await SendSignedAsync(HttpMethod.Post, "/v1.0/migration/password/register", $$"""{"migration_password":"{{password}}"}""");

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, code, message);
    }

    [Theory(DisplayName = "Ggl migration password should answer like an empty password when the body is ")]
    [InlineData("not JSON", "password")]
    [InlineData("null", "null")]
    public async Task Test3(string _, string body)
    {
        Given("a code already issued");
        _transfer = Issued();

        When("I send that body");
        var response = await SendSignedAsync(HttpMethod.Post, "/v1.0/migration/password/register", body);

        Then("I expect the GGL failure");
        await ShouldBeGglFailureAsync(response, 6001, "The transfer password is empty.");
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
