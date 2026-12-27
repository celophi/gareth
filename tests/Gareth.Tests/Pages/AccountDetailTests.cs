using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class AccountDetailTests : BunitContext
{
    private const long UserId = 1000001;
    private static readonly AccountBalanceSummary Initial = new(UserId, "Quilta", 1200, 80);

    private static AccountBalanceSummary WithTraderPoints(int releasePoints, int treasurePoints = 0) => new(UserId, "Quilta", 1200, 80)
    {
        TraderPoints =
        [
            new TraderPointSummary(6007002001, "Release Celebration Harvest", releasePoints, 10000, true),
            new TraderPointSummary(6007002002, "Treasure Rush Harvest", treasurePoints, 10000, false),
        ],
    };

    private static AccountBalanceSummary WithEventPoints(int normal = 1548, int highLevel = 0) => new(UserId, "Quilta", 1200, 80)
    {
        EventPoints =
        [
            new EventPointSummary(401020011, "EP (Trail to the Toughest)", normal, 999999999, true),
            new EventPointSummary(401020012, "High Level EP (Trail to the Toughest)", highLevel, 999999999, false),
        ],
    };

    private static AccountBalanceSummary WithUpgradeItems(int tomeQuantity = 50, int serumQuantity = 0, int orbQuantity = 0) => new(UserId, "Quilta", 1200, 80)
    {
        UpgradeItems =
        [
            new UpgradeItemSummary(1020001, "Experience Tome (S)", "Experience Tomes", tomeQuantity, 99999, true),
            new UpgradeItemSummary(1120001, "Health Serum", "Serums", serumQuantity, 99999, false),
            new UpgradeItemSummary(1070001, "Awakening Orb", "Awakening Orbs", orbQuantity, 99999, true),
        ],
    };

    [Fact(DisplayName = "Account detail should show the player's current Lucre and free Spirit Crystals")]
    public void Test1()
    {
        Given("the account has two balances");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(Initial) });

        When("I show the account detail page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the account identity and current balances");
        cut.Find("h1").TextContent.Should().Be("Account 1000001");
        cut.Markup.Should().Contain("Quilta").And.Contain("1,200").And.Contain("80");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("1200");
        cut.Find("#crystals-amount").GetAttribute("value").Should().Be("80");
    }

    [Fact(DisplayName = "Account detail should save Lucre separately and refresh a changed crystal balance")]
    public void Test2()
    {
        Given("a crystal balance changes while Lucre is being edited");
        var saved = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 2400, 70));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        Given("Lucre 2400 is entered");
        cut.Find("#lucre-amount").Change("2400");

        When("I save Lucre");
        cut.FindAll("form")[0].Submit();

        Then("I expect only the Lucre request with the previous Lucre as a guard");
        saved.Should().Equal(new AccountBalanceChange(1200, 2400));
        cut.Find("#crystals-amount").GetAttribute("value").Should().Be("70");
        cut.Find("[role=status]").TextContent.Should().Be("Lucre set to 2,400.");
    }

    [Fact(DisplayName = "Account detail should save free crystals without changing Lucre")]
    public void Test3()
    {
        Given("the account has free crystals");
        var saved = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetFreeCrystals = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 1200, 200));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("200 free crystals are entered");
        cut.Find("#crystals-amount").Change("200");

        When("I save free crystals");
        cut.FindAll("form")[1].Submit();

        Then("I expect a free crystal request guarded by the original amount");
        saved.Should().Equal(new AccountBalanceChange(80, 200));
        cut.Find("[role=status]").TextContent.Should().Be("Free Spirit Crystals set to 200.");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("1200");
    }

    [Theory(DisplayName = "Account detail should reject an invalid Lucre balance of ")]
    [InlineData("-1")]
    [InlineData("1000000000")]
    [InlineData("1.5")]
    public void Test4(string invalidAmount)
    {
        Given("the account detail page is loaded");
        var calls = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, _) =>
            {
                calls++;
                return Task.FromResult(Initial);
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("the invalid Lucre balance is entered");
        cut.Find("#lucre-amount").Change(invalidAmount);

        When("I try to save it");
        cut.FindAll("form")[0].Submit();

        Then("I expect a validation error without an api call");
        calls.Should().Be(0);
        cut.Find("[role=alert]").TextContent.Should().Be("Enter a whole number from 0 to 999,999,999.");
    }

    [Fact(DisplayName = "Account detail should reload current balances after a stale save")]
    public void Test5()
    {
        Given("the account's Lucre changes after the page loads");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? Initial : new AccountBalanceSummary(UserId, "Quilta", 1500, 75)),
            SetLucre = (_, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("Lucre 2400 is entered from the old page state");
        cut.Find("#lucre-amount").Change("2400");

        When("I save Lucre");
        cut.FindAll("form")[0].Submit();

        Then("I expect a conflict alert and refreshed values");
        loads.Should().Be(2);
        cut.Find("[role=alert]").TextContent.Should().Contain("changed since the page loaded");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("1500");
        cut.Find("#crystals-amount").GetAttribute("value").Should().Be("75");
    }

    [Fact(DisplayName = "Account detail should explain when an account has no enrolled player")]
    public void Test6()
    {
        Given("the api finds no enrolled player");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => throw new HttpRequestException("Missing", null, HttpStatusCode.NotFound),
        });

        When("I show the account detail page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a not enrolled alert and no balance editor");
        cut.Find("[role=alert]").TextContent.Should().Contain("no enrolled player");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should show the server's validation reason when a save fails")]
    public void Test7()
    {
        Given("the server refuses a crystal change");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetFreeCrystals = (_, _) => throw new HttpRequestException("Crystal limit exceeded.", null, HttpStatusCode.BadRequest),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("100 free crystals are entered");
        cut.Find("#crystals-amount").Change("100");

        When("I save free crystals");
        cut.FindAll("form")[1].Submit();

        Then("I expect the server's reason and no success message");
        cut.Find("[role=alert]").TextContent.Should().Be("Crystal limit exceeded.");
        cut.FindAll("[role=status]").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should show a loading message while the api has not responded")]
    public void Test8()
    {
        Given("the api has not responded");
        var response = new TaskCompletionSource<AccountBalanceSummary>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => response.Task });

        When("I show the account detail page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a loading message and no form yet");
        cut.Find("[role=status]").TextContent.Should().Contain("Loading account balances");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should guard a crystal save with a balance refreshed after saving Lucre")]
    public void Test9()
    {
        Given("the account's crystals drop while Lucre is saved");
        var saved = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, _) => Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 2400, 70)),
            SetFreeCrystals = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 2400, 90));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#lucre-amount").Change("2400");
        cut.FindAll("form")[0].Submit();
        cut.Find("#crystals-amount").Change("90");

        When("I save free crystals");
        cut.FindAll("form")[1].Submit();

        Then("I expect the refreshed crystal amount in the guard");
        saved.Should().Equal(new AccountBalanceChange(70, 90));
    }

    [Fact(DisplayName = "Account detail should edit a selected harvest's zero trader-point balance without changing another harvest")]
    public void Test10()
    {
        Given("one harvest has points and another has none");
        var calls = new List<(long ItemId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithTraderPoints(2600)),
            SetTraderPoints = (_, itemId, change) =>
            {
                calls.Add((itemId, change));
                return Task.FromResult(WithTraderPoints(2600, 300));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("I select the zero-balance harvest and enter 300 points");
        cut.Find("#trader-points-choice").Change("6007002002");
        cut.Find("#trader-points-amount").GetAttribute("value").Should().Be("0");
        cut.Find("#trader-points-amount").Change("300");

        When("I save its trader points");
        cut.FindAll("form")[2].Submit();

        Then("I expect a guarded update for just that harvest and the new balance on screen");
        calls.Should().Equal((6007002002, new AccountBalanceChange(0, 300)));
        cut.Find("#trader-points-amount").GetAttribute("value").Should().Be("300");
        cut.Find("[role=status]").TextContent.Should().Contain("Treasure Rush Harvest set to 300.");
        cut.Find("#trader-points-choice").TextContent.Should().Contain("Release Celebration Harvest · 2,600");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("1200");
    }

    [Fact(DisplayName = "Account detail should refresh trader points after a stale save")]
    public void Test11()
    {
        Given("Release Celebration trader points changed after the page loaded");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? WithTraderPoints(2600) : WithTraderPoints(2700)),
            SetTraderPoints = (_, _, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#trader-points-amount").Change("2800");

        When("I save the stale balance");
        cut.FindAll("form")[2].Submit();

        Then("I expect a conflict alert and the refreshed current balance");
        loads.Should().Be(2);
        cut.Find("[role=alert]").TextContent.Should().Contain("changed since the page loaded");
        cut.Find("#trader-points-amount").GetAttribute("value").Should().Be("2700");
    }

    [Fact(DisplayName = "Account detail should reject trader points above the selected harvest's cap")]
    public void Test12()
    {
        Given("the selected harvest has a 10,000 point cap");
        var calls = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithTraderPoints(2600)),
            SetTraderPoints = (_, _, _) =>
            {
                calls++;
                return Task.FromResult(WithTraderPoints(2600));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#trader-points-amount").Change("10001");

        When("I try to save above the cap");
        cut.FindAll("form")[2].Submit();

        Then("I expect a validation error without changing the account");
        calls.Should().Be(0);
        cut.Find("[role=alert]").TextContent.Should().Be("Enter a whole number from 0 to 10,000.");
    }

    [Fact(DisplayName = "Account detail should group upgrade items and show each balance, cap, and release availability")]
    public void Test13()
    {
        Given("the account has experience tomes, serums, and awakening orbs");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(WithUpgradeItems()) });

        When("I show the account detail page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the three groups and each item's current balance and limit");
        cut.FindAll(".upgrade-items-editor h3").Select(heading => heading.TextContent)
            .Should().Equal("Experience Tomes", "Serums", "Awakening Orbs");
        cut.Find("[data-item-id='1020001']").TextContent.Should().Contain("Current: 50").And.Contain("Limit: 99,999");
        cut.Find("[data-item-id='1120001']").TextContent.Should().Contain("Current: 0").And.Contain("Not available at the current game date.");
        cut.Find("[data-item-id='1070001']").TextContent.Should().Contain("Awakening Orb");
    }

    [Fact(DisplayName = "Account detail should save one serum's zero balance without changing other upgrade items")]
    public void Test14()
    {
        Given("the account has an unreleased serum with no balance");
        var saved = new List<(long ItemId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithUpgradeItems()),
            SetUpgradeItem = (_, itemId, change) =>
            {
                saved.Add((itemId, change));
                return Task.FromResult(WithUpgradeItems(serumQuantity: 9999));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        Given("I enter 9,999 for that serum");
        cut.Find("#upgrade-amount-1120001").Change("9999");

        When("I save only that serum");
        cut.Find("[data-item-id='1120001'] form").Submit();

        Then("I expect the serum item ID and its old zero balance to guard the update");
        saved.Should().Equal((1120001, new AccountBalanceChange(0, 9999)));
        cut.Find("#upgrade-amount-1120001").GetAttribute("value").Should().Be("9999");
        cut.Find("#upgrade-amount-1020001").GetAttribute("value").Should().Be("50");
        cut.Find("[data-item-id='1120001'] [role=status]").TextContent.Should().Be("Health Serum set to 9,999.");
    }

    [Fact(DisplayName = "Account detail should reload an upgrade item after a stale save")]
    public void Test15()
    {
        Given("the tome balance changes after the page loads");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? WithUpgradeItems() : WithUpgradeItems(tomeQuantity: 60)),
            SetUpgradeItem = (_, _, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#upgrade-amount-1020001").Change("9999");

        When("I save from the stale page");
        cut.Find("[data-item-id='1020001'] form").Submit();

        Then("I expect the current amount and conflict explanation");
        loads.Should().Be(2);
        cut.Find("#upgrade-amount-1020001").GetAttribute("value").Should().Be("60");
        cut.Find("[data-item-id='1020001'] [role=alert]").TextContent.Should().Contain("changed since the page loaded");
    }

    [Fact(DisplayName = "Account detail should reject an upgrade-item amount above its cap")]
    public void Test16()
    {
        Given("the account has an Awakening Orb with a 99,999 cap");
        var calls = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithUpgradeItems()),
            SetUpgradeItem = (_, _, _) =>
            {
                calls++;
                return Task.FromResult(WithUpgradeItems());
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#upgrade-amount-1070001").Change("100000");

        When("I try to save above the cap");
        cut.Find("[data-item-id='1070001'] form").Submit();

        Then("I expect validation before any api request");
        calls.Should().Be(0);
        cut.Find("[data-item-id='1070001'] [role=alert]").TextContent.Should().Be("Enter a whole number from 0 to 99,999.");
    }

    [Fact(DisplayName = "Account detail should show each category of upgrade items in the order the server gives them")]
    public void Test17()
    {
        Given("the account has an alloy, Echo Seed, Salamando Copper, a tome, and an item in a future category");
        var withMaterials = new AccountBalanceSummary(UserId, "Quilta", 1200, 80)
        {
            UpgradeItems =
            [
                new UpgradeItemSummary(1044001, "Salamando Copper", "Elemental crystals", 7, 99999, true),
                new UpgradeItemSummary(1030001, "Echo Seed", "Echo materials", 0, 99999, true),
                new UpgradeItemSummary(1050001, "Altena Alloy (S)", "Altena Alloys", 12, 99999, true),
                new UpgradeItemSummary(9900001, "Future Token", "Future materials", 1, 99999, true),
                new UpgradeItemSummary(1020001, "Experience Tome (S)", "Experience Tomes", 50, 99999, true),
            ],
        };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(withMaterials) });

        When("I show the account detail page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the returned categories in the order the server gave, and a separate editor for each material");
        cut.Find("#upgrade-items-heading").TextContent.Should().Be("Inventory items");
        cut.FindAll(".upgrade-items-editor h3").Select(heading => heading.TextContent)
            .Should().Equal("Elemental crystals", "Echo materials", "Altena Alloys", "Future materials", "Experience Tomes");
        cut.Find("[data-item-id='1050001']").TextContent.Should().Contain("Altena Alloy (S)").And.Contain("Current: 12");
        cut.Find("[data-item-id='1030001']").TextContent.Should().Contain("Echo Seed").And.Contain("Current: 0");
        cut.Find("#upgrade-amount-1030001").GetAttribute("value").Should().Be("0");
        cut.Find("[data-item-id='1044001']").TextContent.Should().Contain("Salamando Copper").And.Contain("Current: 7");
        cut.Find("#upgrade-amount-1044001").GetAttribute("value").Should().Be("7");
    }

    [Theory(DisplayName = "Account detail should show the server reason or a retry message when saving trader points returns ")]
    [InlineData(HttpStatusCode.BadRequest, "Point limit exceeded.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Could not save this balance. Is the API running?")]
    public void Test18(HttpStatusCode status, string expectedMessage)
    {
        Given("the account has a harvest balance and the API refuses the change");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithTraderPoints(2600)),
            SetTraderPoints = (_, _, _) => throw new HttpRequestException("Point limit exceeded.", null, status),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#trader-points-amount").Change("3000");

        When("I save the harvest balance");
        cut.FindAll("form")[2].Submit();

        Then("I expect an actionable error and my unsaved input to remain");
        cut.Find("[role=alert]").TextContent.Should().Be(expectedMessage);
        cut.Find("#trader-points-amount").GetAttribute("value").Should().Be("3000");
        cut.FindAll("[role=status]").Should().BeEmpty();
    }

    [Theory(DisplayName = "Account detail should show the server reason or a retry message when saving an inventory item returns ")]
    [InlineData(HttpStatusCode.BadRequest, "Item limit exceeded.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Could not save this balance. Is the API running?")]
    public void Test19(HttpStatusCode status, string expectedMessage)
    {
        Given("the account has a tome and the API refuses the change");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithUpgradeItems()),
            SetUpgradeItem = (_, _, _) => throw new HttpRequestException("Item limit exceeded.", null, status),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#upgrade-amount-1020001").Change("9999");

        When("I save the tome balance");
        cut.Find("[data-item-id='1020001'] form").Submit();

        Then("I expect an actionable error for that item and my unsaved input to remain");
        cut.Find("[data-item-id='1020001'] [role=alert]").TextContent.Should().Be(expectedMessage);
        cut.Find("#upgrade-amount-1020001").GetAttribute("value").Should().Be("9999");
        cut.FindAll("[role=status]").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should explain when the account API is unavailable")]
    public void Test20()
    {
        Given("the account API is unavailable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => throw new HttpRequestException("Unavailable", null, HttpStatusCode.ServiceUnavailable),
        });

        When("I open the account page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a connection hint and no editable balances");
        cut.Find("[role=alert]").TextContent.Should().Contain("Could not load the account");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should preserve a Lucre draft when the API is unavailable")]
    public void Test21()
    {
        Given("the account loads but the API becomes unavailable while saving Lucre");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, _) => throw new HttpRequestException("Unavailable", null, HttpStatusCode.ServiceUnavailable),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#lucre-amount").Change("2400");

        When("I save Lucre");
        cut.FindAll("form")[0].Submit();

        Then("I expect a retry hint and my unsaved amount to remain");
        cut.Find("[role=alert]").TextContent.Should().Be("Could not save this balance. Is the API running?");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("2400");
    }

    [Fact(DisplayName = "Account detail should identify a player whose name is still blank")]
    public void Test22()
    {
        Given("an enrolled account has no player name yet");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(new AccountBalanceSummary(UserId, "", 1200, 80)),
        });

        When("I open the account page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a placeholder instead of an empty identity");
        cut.Markup.Should().Contain("(not named yet)");
    }

    [Fact(DisplayName = "Account detail should show distinct normal and High Level EP balances with release status")]
    public void Test23()
    {
        Given("the account has two kinds of EP for one story event");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(WithEventPoints()) });

        When("I open the account page");
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the active normal EP selected and High Level EP identified separately");
        cut.Find("#event-points-heading").TextContent.Should().Be("Event points (EP)");
        cut.Find("#event-points-choice").TextContent.Should().Contain("EP (Trail to the Toughest)")
            .And.Contain("High Level EP (Trail to the Toughest)").And.Contain("Not currently available");
        cut.Find("#event-points-editor .point-current").TextContent.Should().Contain("1,548").And.Contain("999,999,999");
        cut.Find("label[for='event-points-amount']").TextContent.Should().Be("New EP (Trail to the Toughest) balance");
        cut.Find("#event-points-amount").GetAttribute("value").Should().Be("1548");
    }

    [Fact(DisplayName = "Account detail should save only the selected High Level EP with the old balance as a guard")]
    public void Test24()
    {
        Given("the account has normal and High Level EP");
        var calls = new List<(long PointId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, pointId, change) =>
            {
                calls.Add((pointId, change));
                return Task.FromResult(WithEventPoints(highLevel: 9999));
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-choice").Change("401020012");
        cut.Find("#event-points-amount").Change("9999");

        When("I save the selected EP balance");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect a guarded request for only High Level EP and fresh balances");
        calls.Should().Equal((401020012, new AccountBalanceChange(0, 9999)));
        cut.Find("#event-points-editor .point-current").TextContent.Should().Contain("9,999");
        cut.Find("#event-points-editor [role=status]").TextContent.Should().Be("High Level EP (Trail to the Toughest) set to 9,999.");
        cut.Find("#event-points-choice").TextContent.Should().Contain("EP (Trail to the Toughest) · 1,548");
    }

    [Theory(DisplayName = "Account detail should reject invalid EP of ")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("1000000000")]
    public void Test25(string invalidAmount)
    {
        Given("the account has EP but the new amount is outside its limit");
        var calls = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, _, _) =>
            {
                calls++;
                return Task.FromResult(WithEventPoints());
            },
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-amount").Change(invalidAmount);

        When("I try to save the EP balance");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect a limit message without an API request");
        calls.Should().Be(0);
        cut.Find("#event-points-editor [role=alert]").TextContent.Should().Be("Enter a whole number from 0 to 999,999,999.");
    }

    [Fact(DisplayName = "Account detail should reload EP after a concurrent change")]
    public void Test26()
    {
        Given("normal EP changed after the account page loaded");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? WithEventPoints() : WithEventPoints(normal: 1600)),
            SetEventPoints = (_, _, _) => throw new HttpRequestException("Stale EP", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-amount").Change("9999");

        When("I save from the stale page");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect the current EP and a retry message");
        loads.Should().Be(2);
        cut.Find("#event-points-editor [role=alert]").TextContent.Should().Contain("changed since the page loaded");
        cut.Find("#event-points-amount").GetAttribute("value").Should().Be("1600");
    }

    [Theory(DisplayName = "Account detail should explain an EP save failure with status ")]
    [InlineData(HttpStatusCode.BadRequest, "EP limit exceeded.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Could not save this balance. Is the API running?")]
    public void Test27(HttpStatusCode status, string expectedMessage)
    {
        Given("the account has EP but the API refuses the change");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, _, _) => throw new HttpRequestException("EP limit exceeded.", null, status),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-amount").Change("9999");

        When("I save EP");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect an actionable error while my draft stays visible");
        cut.Find("#event-points-editor [role=alert]").TextContent.Should().Be(expectedMessage);
        cut.Find("#event-points-amount").GetAttribute("value").Should().Be("9999");
    }

    [Fact(DisplayName = "Account detail should hide the EP form when its selected event is no longer in the catalog")]
    public void Test28()
    {
        Given("the account has two EP balances");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        When("the selected event no longer matches a catalog entry");
        cut.Find("#event-points-choice").Change("999999999");

        Then("I expect no stale amount or editable EP form");
        cut.FindAll("#event-points-editor form").Should().BeEmpty();
        cut.FindAll("#event-points-editor .point-current").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should show that a player disappeared during a stale EP save")]
    public void Test29()
    {
        Given("the account disappears after a concurrent EP change");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => ++loads == 1
                ? Task.FromResult(WithEventPoints())
                : throw new HttpRequestException("Player missing", null, HttpStatusCode.NotFound),
            SetEventPoints = (_, _, _) => throw new HttpRequestException("Stale EP", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-amount").Change("9999");

        When("I save from the stale page");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect the account-not-enrolled message instead of an obsolete EP editor");
        loads.Should().Be(2);
        cut.Find("[role=alert]").TextContent.Should().Be("This account has no enrolled player.");
        cut.FindAll("#event-points-editor form").Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should select a remaining event when the saved EP disappears from the catalog")]
    public void Test30()
    {
        Given("the account initially has normal and High Level EP");
        var remaining = new AccountBalanceSummary(UserId, "Quilta", 1200, 80)
        {
            EventPoints = [new EventPointSummary(401020011, "EP (Trail to the Toughest)", 1548, 999999999, true)],
        };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, _, _) => Task.FromResult(remaining),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-choice").Change("401020012");
        cut.Find("#event-points-amount").Change("9999");

        When("I save High Level EP and the API no longer lists that event");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect the remaining event selected with its own current amount");
        cut.Find("#event-points-choice").GetAttribute("value").Should().Be("401020011");
        cut.Find("#event-points-amount").GetAttribute("value").Should().Be("1548");
    }

    [Fact(DisplayName = "Account detail should keep the conflict message on screen while a slow API reloads the balances")]
    public async Task Test31()
    {
        Given("Lucre changed after the page loaded, and the API takes a while to answer the reload");
        var reload = new TaskCompletionSource<AccountBalanceSummary>();
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => ++loads == 1 ? Task.FromResult(Initial) : reload.Task,
            SetLucre = (_, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#lucre-amount").Change("2400");
        var save = cut.FindAll("form")[0].SubmitAsync();

        When("the API answers the reload");
        reload.SetResult(new AccountBalanceSummary(UserId, "Quilta", 1500, 80));
        await save;

        Then("I expect the conflict message beside the current amount");
        cut.Find("[role=alert]").TextContent.Should().Contain("changed since the page loaded");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("1500");
    }

    [Fact(DisplayName = "Account detail should keep every editor closed while a balance is being saved")]
    public async Task Test32()
    {
        Given("the API takes a while to save Lucre");
        var response = new TaskCompletionSource<AccountBalanceSummary>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetLucre = (_, _) => response.Task,
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#lucre-amount").Change("2400");

        When("I save Lucre");
        var save = cut.FindAll("form")[0].SubmitAsync();

        Then("I expect the other editors disabled until the save ends");
        cut.Find("#crystals-amount").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#event-points-choice").HasAttribute("disabled").Should().BeTrue();
        response.SetResult(WithEventPoints());
        await save;
        cut.Find("#crystals-amount").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact(DisplayName = "Account detail should keep an amount typed in one editor when another one is saved")]
    public void Test33()
    {
        Given("new Lucre and crystal amounts are typed, and neither is saved");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, _) => Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 2400, 80)),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#crystals-amount").Change("200");
        cut.Find("#lucre-amount").Change("2400");

        When("I save Lucre");
        cut.FindAll("form")[0].Submit();

        Then("I expect the typed crystal amount to remain");
        cut.Find("#crystals-amount").GetAttribute("value").Should().Be("200");
    }

    [Fact(DisplayName = "Account detail should clear the last message when another event is chosen")]
    public void Test34()
    {
        Given("an EP balance was just saved");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, _, _) => Task.FromResult(WithEventPoints(normal: 9999)),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-amount").Change("9999");
        cut.Find("#event-points-editor form").Submit();

        When("I choose the other difficulty");
        cut.Find("#event-points-choice").Change("401020012");

        Then("I expect its own amount and no message about the first one");
        cut.Find("#event-points-amount").GetAttribute("value").Should().Be("0");
        cut.FindAll("#event-points-editor [role=status]").Should().BeEmpty();
        cut.Find("#event-points-editor").TextContent.Should().Contain("No EP Trader takes these points");
    }

    [Fact(DisplayName = "Account detail should keep the import message on screen while a slow API reloads the balances")]
    public async Task Test35()
    {
        Given("a player export is ready to import, and the API takes a while to answer the reload");
        var reload = new TaskCompletionSource<AccountBalanceSummary>();
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => ++loads == 1 ? Task.FromResult(Initial) : reload.Task,
            ImportPlayer = (_, _) => Task.FromResult(new AccountPlayerImportSummary(UserId, "Randi")),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(
            """{"formatVersion":1,"sourceUserId":1000002,"playerName":"Randi","player":{"name":"Randi"},"sha256":"00"}""", "randi.json"));
        cut.Find("#player-import-confirmation").Input("1000001");
        var import = cut.Find("#player-import-button").ClickAsync();

        When("the API answers the reload");
        reload.SetResult(new AccountBalanceSummary(UserId, "Randi", 5000, 80));
        await import;

        Then("I expect the import message beside the imported balances");
        cut.Find(".account-transfer [role=status]").TextContent.Should().Contain("Imported Randi");
        cut.Find("#lucre-amount").GetAttribute("value").Should().Be("5000");
    }

    [Fact(DisplayName = "Account detail should keep the order of the events after a save, so the chosen event stays the one shown")]
    public void Test36()
    {
        Given("the player holds one event's High Level EP and neither of the other two points");
        static AccountBalanceSummary Account(int last) => new(UserId, "Quilta", 1200, 80)
        {
            EventPoints =
            [
                new EventPointSummary(401020022, "EP (Deviant Fruit)", 0, 999999999, true),
                new EventPointSummary(401020023, "High Level EP (Deviant Fruit)", 500, 999999999, true),
                new EventPointSummary(401020046, "Ranking EP", last, 999999999, true),
            ],
        };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Account(0)),
            SetEventPoints = (_, _, _) => Task.FromResult(Account(1234)),
        });
        var cut = Render<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        cut.Find("#event-points-choice").Change("401020046");
        cut.Find("#event-points-amount").Change("1234");

        When("I save the last event's EP");
        cut.Find("#event-points-editor form").Submit();

        Then("I expect the points held when the page loaded first, and the rest where they were");
        cut.FindAll("#event-points-choice option").Select(option => option.GetAttribute("value"))
            .Should().Equal("401020023", "401020022", "401020046");
        cut.Find("#event-points-choice").GetAttribute("value").Should().Be("401020046");
    }
}
