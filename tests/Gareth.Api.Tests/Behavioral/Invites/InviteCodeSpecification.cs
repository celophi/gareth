using Gareth.Api.Tests.TestModels.Invites;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestInviteMasterData;

namespace Gareth.Api.Tests.Behavioral.Invites;

public class InviteCodeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private List<PlayerDataModel> _invitees = [];

    private readonly TestInviteCodeRequestViewModel _request = new()
    {
        MasterInviteId = InviteId,
        Hdr = Defaults.Hdr,
    };

    public InviteCodeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        mocks.Database.MockPlayerStore(() => _player, saved => _player = saved);
        mocks.Database
            .Setup(a => a.ListInviteesAsync(Defaults.AccountNumber))
            .ReturnsAsync(() => _invitees);
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpInvites();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Invite code should give the player's own code and no rewards when nobody has entered it")]
    public async Task Test1()
    {
        When("I open the invite screen");
        var response = await _httpClient.PostGameAsync("/api/invite/code", _request, Defaults.PlayerId);

        Then("I expect my code, both conditions at zero and an empty reward");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("inviteCode").GetString().Should().Be(InviteCodeOf(Defaults.AccountNumber));
        body.GetProperty("invites").GetRawText().Should().Be(
            $$"""[{"masterInviteConditionId":{{FirstChapterConditionId}},"rewardIssueCount":0},{"masterInviteConditionId":{{ThirdChapterConditionId}},"rewardIssueCount":0}]""");
        body.GetProperty("reward").GetProperty("gifts").GetArrayLength().Should().Be(0);
        body.ShouldContainNoNulls();
    }

    [Fact(DisplayName = "Invite code should send a gift for each invited player who cleared a condition's chapter")]
    public async Task Test2()
    {
        Given("three invited players cleared the first chapter, and one of them the third chapter too");
        _invitees = [Invitee(2, FirstChapterId), Invitee(3, FirstChapterId, ThirdChapterId), Invitee(4, FirstChapterId), Invitee(5)];

        When("I open the invite screen");
        var response = await _httpClient.PostGameAsync("/api/invite/code", _request, Defaults.PlayerId);

        Then("I expect four gifts of gems in the gift box, and the counts saved");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("invites").GetRawText().Should().Be(
            $$"""[{"masterInviteConditionId":{{FirstChapterConditionId}},"rewardIssueCount":3},{"masterInviteConditionId":{{ThirdChapterConditionId}},"rewardIssueCount":1}]""");
        var gifts = body.GetProperty("reward").GetProperty("gifts").EnumerateArray().ToList();
        gifts.Should().HaveCount(4).And.OnlyContain(gift =>
            gift.GetProperty("itemCount").GetInt32() == SenderGems && gift.GetProperty("masterReasonId").GetInt64() == ConditionClearedReasonId);
        _player.Gifts.Should().HaveCount(4);
        _player.Gems.Should().Be(0);
        _player.InviteRewards.Should().Equal(
            new InviteRewardDataModel { MasterInviteConditionId = FirstChapterConditionId, Count = 3 },
            new InviteRewardDataModel { MasterInviteConditionId = ThirdChapterConditionId, Count = 1 });
    }

    [Fact(DisplayName = "Invite code should only send the gifts not sent before")]
    public async Task Test3()
    {
        Given("two invited players cleared the first chapter, and one gift was sent for it already");
        _invitees = [Invitee(2, FirstChapterId), Invitee(3, FirstChapterId)];
        _player = _player with { InviteRewards = [new InviteRewardDataModel { MasterInviteConditionId = FirstChapterConditionId, Count = 1 }] };

        When("I open the invite screen");
        var response = await _httpClient.PostGameAsync("/api/invite/code", _request, Defaults.PlayerId);

        Then("I expect one new gift");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("gifts").GetArrayLength().Should().Be(1);
        _player.InviteRewards.Should().ContainSingle().Which.Count.Should().Be(2);
    }

    [Fact(DisplayName = "Invite code should stop at each condition's reward limit")]
    public async Task Test4()
    {
        Given("seven invited players cleared the first chapter");
        _invitees = [.. Enumerable.Range(2, 7).Select(number => Invitee(number, FirstChapterId))];

        When("I open the invite screen");
        var response = await _httpClient.PostGameAsync("/api/invite/code", _request, Defaults.PlayerId);

        Then("I expect five gifts, the limit");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("gifts").GetArrayLength().Should().Be(5);
        _player.InviteRewards.Should().ContainSingle().Which.Count.Should().Be(5);
    }

    [Fact(DisplayName = "Invite code should refuse with the game's invalid invite code when the campaign is not open")]
    public async Task Test5()
    {
        Given("the campaign closed yesterday");
        _masterDataProviderMock.SetUpInvites(new ReleaseWindow(null, Defaults.UtcNow.UtcDateTime.AddDays(-1), false));

        When("I open the invite screen");
        var response = await _httpClient.PostGameAsync("/api/invite/code", _request, Defaults.PlayerId);

        Then("I expect it refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InviteClosed",
            "No invite campaign is open, or the player started playing before it began.",
            $"Invite campaign {InviteId} is not open.");
    }

    private static PlayerDataModel Invitee(long number, params long[] clearedChapterIds) => new()
    {
        Number = number,
        InvitedBy = Defaults.AccountNumber,
        QuestChapters = [.. clearedChapterIds.Select(chapterId => new QuestChapterDataModel { MasterQuestChapterId = chapterId, ClearCount = 1 })],
    };
}
