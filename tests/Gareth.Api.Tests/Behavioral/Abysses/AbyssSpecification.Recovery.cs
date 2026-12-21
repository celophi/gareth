using Gareth.Api.Abysses;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public partial class AbyssSpecification
{
    [Fact(DisplayName = "Abyss recovery should sell one try at the first price when the game sends no quantity")]
    public async Task Test5()
    {
        Given("both tries used today");
        _player = _player with { Abysses = [Abyss() with { ChallengeCount = 2, LastChallengedAt = Defaults.UtcNowUnixSeconds }] };

        When("I buy a try, as the game does, with a quantity of zero");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect one try bought for 100 gems");
        await response.ShouldBeOkWithGameResponseAsync(new AbyssRecoveryResponseViewModel(
            0,
            new AbyssTicketStructViewModel(AbyssId, 2, 1, 1, Defaults.UtcNowGameTime, Defaults.UtcNowGameTime),
            new GemStructViewModel(0, 900)));
    }

    [Fact(DisplayName = "Abyss recovery should refuse a try past the daily limit")]
    public async Task Test6()
    {
        Given("five tries bought today");
        _player = _player with
        {
            Abysses = [Abyss() with { RecoveryChallengeCount = 5, DailyRecoveryChallengeCount = 5, LastRecoveredAt = Defaults.UtcNowUnixSeconds }],
        };

        When("I buy another");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect the limit error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssRecoveryLimit", "No more tries can be bought for this abyss today.", $"1 more tries would pass today's limit of 5 for abyss {AbyssId}.");
    }
}
