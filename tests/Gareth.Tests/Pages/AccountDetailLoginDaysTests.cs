using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public sealed class AccountDetailLoginDaysTests : BunitContext
{
    [Fact(DisplayName = "Account detail should raise login days with the displayed count as a guard")]
    public void Test1()
    {
        Given("an account with fourteen recorded login days");
        var before = new AccountBalanceSummary(1000001, "Quilta", 1200, 80) { LoginDays = 14 };
        var sent = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(before),
            SetLoginDays = (_, change) =>
            {
                sent.Add(change);
                return Task.FromResult(before with { LoginDays = 30 });
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, 1000001));

        Given("the editor shows the current count and thirty is entered");
        screen.Field("New login-day total").Value.Should().Be("14");
        screen.Type("New login-day total", "30");

        When("I save the new count");
        screen.Press("Save Login days");

        Then("I expect the guarded request and the new count on the page");
        sent.Should().Equal(new AccountBalanceChange(14, 30));
        screen.Field("New login-day total").Value.Should().Be("30");
        screen.Status.Should().Be("Login days set to 30.");
        screen.Text.Should().Contain("Login days can only increase");
    }
}
