using Gareth.Api.Tests.TestModels.Invites;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestInviteMasterData;

namespace Gareth.Api.Tests.Behavioral.Invites;

public class InviteRegisterSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long Inviter = 2;

    private readonly HttpClient _httpClient;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private readonly PlayerDataModel _inviter = new()
    {
        Number = Inviter,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public InviteRegisterSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        mocks.Database.MockPlayerStore(() => _player, saved => _player = saved);
        mocks.Database
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => number switch
            {
                Defaults.AccountNumber => _player,
                Inviter => _inviter,
                _ => null,
            });
        webApplicationFactory.Mock<IMasterDataProvider>().SetUpInvites();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Invite register should save the inviter and send the new player's gift")]
    public async Task Test1()
    {
        When("I enter the inviter's code in lower case");
        var response = await RegisterAsync(InviteCodeOf(Inviter).ToLowerInvariant());

        Then("I expect one gift of gems, and the inviter saved");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var gift = body.GetProperty("reward").GetProperty("gifts").EnumerateArray().Should().ContainSingle().Subject;
        gift.GetProperty("itemCount").GetInt32().Should().Be(ReceiverGems);
        gift.GetProperty("masterReasonId").GetInt64().Should().Be(CodeEnteredReasonId);
        body.ShouldContainNoNulls();
        _player.InvitedBy.Should().Be(Inviter);
        _player.Gifts.Should().ContainSingle();
    }

    [Theory(DisplayName = "Invite register should refuse with the game's invite not found code when the code is ")]
    [InlineData("")]
    [InlineData("TOO-SHORT")]
    [InlineData("AAAAAAAAAAAAAAA1")]
    [InlineData("AAAAAAAAAAAAAAAB")]
    [InlineData("5LVG4MD7574EDYYZ")]
    public async Task Test2(string inviteCode)
    {
        When("I enter a code that is empty, malformed or belongs to nobody");
        var response = await RegisterAsync(inviteCode);

        Then("I expect it refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InviteCodeNotFound", "No player has this invite code.", $"No player has the invite code {inviteCode}.");
    }

    [Fact(DisplayName = "Invite register should refuse with the game's invite user code when it is the player's own code")]
    public async Task Test3()
    {
        When("I enter my own code");
        var response = await RegisterAsync(InviteCodeOf(Defaults.AccountNumber));

        Then("I expect it refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InviteOwnCode", "A player can't enter their own invite code.", $"Player {Defaults.AccountNumber} entered their own invite code.");
    }

    [Fact(DisplayName = "Invite register should refuse with the game's already registered code when a code was entered before")]
    public async Task Test4()
    {
        Given("I entered player 3's code before");
        _player = _player with { InvitedBy = 3 };

        When("I enter the inviter's code");
        var response = await RegisterAsync(InviteCodeOf(Inviter));

        Then("I expect it refused, and no gift");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InviteAlreadyEntered",
            "The player has already entered an invite code.",
            $"Player {Defaults.AccountNumber} already entered the invite code of player 3.");
        _player.Gifts.Should().BeEmpty();
    }

    [Fact(DisplayName = "Invite register should refuse with the game's invalid invite code when the player started before the campaign")]
    public async Task Test5()
    {
        Given("I started playing before the campaign began");
        _player = _player with { RegisteredAt = ValidRegisteredAt.AddDays(-1).ToUnixTimeSeconds() };

        When("I enter the inviter's code");
        var response = await RegisterAsync(InviteCodeOf(Inviter));

        Then("I expect it refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InviteClosed",
            "No invite campaign is open, or the player started playing before it began.",
            $"Player {Defaults.AccountNumber} started before invite campaign {InviteId} began.");
    }

    private Task<HttpResponseMessage> RegisterAsync(string inviteCode) =>
        _httpClient.PostGameAsync("/api/invite/register", new TestInviteRegisterRequestViewModel { InviteCode = inviteCode, Hdr = Defaults.Hdr }, Defaults.PlayerId);
}
