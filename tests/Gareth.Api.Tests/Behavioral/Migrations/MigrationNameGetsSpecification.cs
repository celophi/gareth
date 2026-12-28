using Gareth.Api.Tests.TestModels.Migrations;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Migrations;

public class MigrationNameGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Password = "mVGZwWJL";
    private const string Code = "DCBAFEHGJKLM";
    private const string Token = "0f0e0d0c0b0a09080706050403020100";
    private const string NewUuid = "11111111222233334444555555555555";

    private static readonly Guid CodeSeed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");
    private static readonly Guid UuidGuid = new("11111111-2222-3333-4444-555555555555");

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Queue<Guid> _guids = new([CodeSeed]);

    private DataTransferDataModel? _transfer;

    public MigrationNameGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Migration name gets should name the player of a recently verified code, whatever key signed it")]
    public async Task Test1()
    {
        Given("a verified code");
        _transfer = Verified(Defaults.UtcNow.ToUnixTimeSeconds());

        When("the new phone asks the player's name, signed with its own key");
        var request = GameHttpRequest.Signed("/api/migration/name/gets", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.XUid);
        request.ReplaceHeader("x-signature", "s-none");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the player's name and user id");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestMigrationNameResponseViewModel>();
        body.Code.Should().Be(0);
        body.Name.Should().Be("Quilto");
        body.UserId.Should().Be(long.Parse(Defaults.PlayerId, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory(DisplayName = "Migration name gets should refuse when the code ")]
    [InlineData("was never verified", false, 0)]
    [InlineData("was verified more than thirty minutes ago", true, 3600)]
    public async Task Test2(string _, bool verified, int secondsAgo)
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

    #endregion
}
