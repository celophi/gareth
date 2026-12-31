using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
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

    private static AccountBalanceSummary WithSpellShards(int quantity) => new(UserId, "Quilta", 1200, 80)
    {
        SpellShards = quantity,
    };

    private static AccountBalanceSummary WithInventoryItems(int tomeQuantity = 50, int serumQuantity = 0, int orbQuantity = 0) => new(UserId, "Quilta", 1200, 80)
    {
        InventoryItems =
        [
            new InventoryItemSummary(1020001, "Experience Tome (S)", "Experience Tomes", tomeQuantity, 99999, true),
            new InventoryItemSummary(1120001, "Health Serum", "Serums", serumQuantity, 99999, false),
            new InventoryItemSummary(1070001, "Awakening Orb", "Awakening Orbs", orbQuantity, 99999, true),
            new InventoryItemSummary(1100004, "Curious Cookie", "Boost items", 5, 99999, true),
            new InventoryItemSummary(1100001, "Ample Incense", "Boost items", 5, 99999, true),
        ],
    };

    [Fact(DisplayName = "Account detail should show the player's current Lucre and free Spirit Crystals")]
    public void Test1()
    {
        Given("the account has two balances");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(Initial) });

        When("I show the account detail page");
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the account identity and current balances");
        screen.Headings[0].Should().Be("Account 1000001");
        screen.Text.Should().Contain("Quilta").And.Contain("1,200").And.Contain("80");
        screen.Link("Send a gift").Address.Should().Be("/gifts?to=1000001");
        screen.Field("New Lucre balance").Value.Should().Be("1200");
        screen.Field("New Free Spirit Crystals balance").Value.Should().Be("80");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        Given("Lucre 2400 is entered");
        screen.Type("New Lucre balance", "2400");

        When("I save Lucre");
        screen.Press("Save Lucre");

        Then("I expect only the Lucre request with the previous Lucre as a guard");
        saved.Should().Equal(new AccountBalanceChange(1200, 2400));
        screen.Field("New Free Spirit Crystals balance").Value.Should().Be("70");
        screen.Status.Should().Be("Lucre set to 2,400.");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("200 free crystals are entered");
        screen.Type("New Free Spirit Crystals balance", "200");

        When("I save free crystals");
        screen.Press("Save Free Spirit Crystals");

        Then("I expect a free crystal request guarded by the original amount");
        saved.Should().Equal(new AccountBalanceChange(80, 200));
        screen.Status.Should().Be("Free Spirit Crystals set to 200.");
        screen.Field("New Lucre balance").Value.Should().Be("1200");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("the invalid Lucre balance is entered");
        screen.Type("New Lucre balance", invalidAmount);

        When("I try to save it");
        screen.Press("Save Lucre");

        Then("I expect a validation error without an api call");
        calls.Should().Be(0);
        screen.Alert.Should().Be("Enter a whole number from 0 to 999,999,999.");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("Lucre 2400 is entered from the old page state");
        screen.Type("New Lucre balance", "2400");

        When("I save Lucre");
        screen.Press("Save Lucre");

        Then("I expect a conflict alert and refreshed values");
        loads.Should().Be(2);
        screen.Alert.Should().Contain("changed since the page loaded");
        screen.Field("New Lucre balance").Value.Should().Be("1500");
        screen.Field("New Free Spirit Crystals balance").Value.Should().Be("75");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a not enrolled alert and no balance editor");
        screen.Alert.Should().Contain("no enrolled player");
        screen.Buttons.Should().BeEmpty();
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("100 free crystals are entered");
        screen.Type("New Free Spirit Crystals balance", "100");

        When("I save free crystals");
        screen.Press("Save Free Spirit Crystals");

        Then("I expect the server's reason and no success message");
        screen.Alert.Should().Be("Crystal limit exceeded.");
        screen.Status.Should().BeNull();
    }

    [Fact(DisplayName = "Account detail should show a loading message while the api has not responded")]
    public void Test8()
    {
        Given("the api has not responded");
        var response = new TaskCompletionSource<AccountBalanceSummary>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => response.Task });

        When("I show the account detail page");
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a loading message and no form yet");
        screen.Status.Should().Contain("Loading account balances");
        screen.Buttons.Should().BeEmpty();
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Lucre balance", "2400");
        screen.Press("Save Lucre");
        screen.Type("New Free Spirit Crystals balance", "90");

        When("I save free crystals");
        screen.Press("Save Free Spirit Crystals");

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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Given("I select the zero-balance harvest and enter 300 points");
        screen.Choose("Harvest", "Treasure Rush Harvest");
        screen.Field("New Treasure Rush Harvest balance").Value.Should().Be("0");
        screen.Type("New Treasure Rush Harvest balance", "300");

        When("I save its trader points");
        screen.Press("Save Treasure Rush Harvest");

        Then("I expect a guarded update for just that harvest and the new balance on screen");
        calls.Should().Equal((6007002002, new AccountBalanceChange(0, 300)));
        screen.Field("New Treasure Rush Harvest balance").Value.Should().Be("300");
        screen.Status.Should().Contain("Treasure Rush Harvest set to 300.");
        screen.Field("Harvest").Choices.Should().ContainSingle(choice => choice.StartsWith("Release Celebration Harvest · 2,600"));
        screen.Field("New Lucre balance").Value.Should().Be("1200");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Release Celebration Harvest balance", "2800");

        When("I save the stale balance");
        screen.Press("Save Release Celebration Harvest");

        Then("I expect a conflict alert and the refreshed current balance");
        loads.Should().Be(2);
        screen.Alert.Should().Contain("changed since the page loaded");
        screen.Field("New Release Celebration Harvest balance").Value.Should().Be("2700");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Release Celebration Harvest balance", "10001");

        When("I try to save above the cap");
        screen.Press("Save Release Celebration Harvest");

        Then("I expect a validation error without changing the account");
        calls.Should().Be(0);
        screen.Alert.Should().Be("Enter a whole number from 0 to 10,000.");
    }

    [Fact(DisplayName = "Account detail should group inventory items and show each balance, cap, and release availability")]
    public void Test13()
    {
        Given("the account has experience tomes, serums, awakening orbs and boosts");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(WithInventoryItems()) });

        When("I show the account detail page");
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the inventory groups and each item's current balance and limit");
        screen.Section("Inventory items").Headings
            .Should().Equal("Inventory items", "Experience Tomes", "Serums", "Awakening Orbs", "Boost items");
        screen.Section("Experience Tome (S)").Text.Should().Contain("Current: 50").And.Contain("Limit: 99,999");
        screen.Section("Health Serum").Text.Should().Contain("Current: 0").And.Contain("Not available at the current game date.");
        screen.Section("Awakening Orb").Text.Should().Contain("Awakening Orb");
    }

    [Fact(DisplayName = "Account detail should save one serum's zero balance without changing other inventory items")]
    public void Test14()
    {
        Given("the account has an unreleased serum with no balance");
        var saved = new List<(long ItemId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithInventoryItems()),
            SetInventoryItem = (_, itemId, change) =>
            {
                saved.Add((itemId, change));
                return Task.FromResult(WithInventoryItems(serumQuantity: 9999));
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        Given("I enter 9,999 for that serum");
        screen.Type("New Health Serum balance", "9999");

        When("I save only that serum");
        screen.Press("Save Health Serum");

        Then("I expect the serum item ID and its old zero balance to guard the update");
        saved.Should().Equal((1120001, new AccountBalanceChange(0, 9999)));
        screen.Field("New Health Serum balance").Value.Should().Be("9999");
        screen.Field("New Experience Tome (S) balance").Value.Should().Be("50");
        screen.Section("Health Serum").Status.Should().Be("Health Serum set to 9,999.");
    }

    [Fact(DisplayName = "Account detail should reload an inventory item after a stale save")]
    public void Test15()
    {
        Given("the tome balance changes after the page loads");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? WithInventoryItems() : WithInventoryItems(tomeQuantity: 60)),
            SetInventoryItem = (_, _, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Experience Tome (S) balance", "9999");

        When("I save from the stale page");
        screen.Press("Save Experience Tome (S)");

        Then("I expect the current amount and conflict explanation");
        loads.Should().Be(2);
        screen.Field("New Experience Tome (S) balance").Value.Should().Be("60");
        screen.Section("Experience Tome (S)").Alert.Should().Contain("changed since the page loaded");
    }

    [Fact(DisplayName = "Account detail should reject an inventory item amount above its cap")]
    public void Test16()
    {
        Given("the account has an Awakening Orb with a 99,999 cap");
        var calls = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithInventoryItems()),
            SetInventoryItem = (_, _, _) =>
            {
                calls++;
                return Task.FromResult(WithInventoryItems());
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Awakening Orb balance", "100000");

        When("I try to save above the cap");
        screen.Press("Save Awakening Orb");

        Then("I expect validation before any api request");
        calls.Should().Be(0);
        screen.Section("Awakening Orb").Alert.Should().Be("Enter a whole number from 0 to 99,999.");
    }

    [Fact(DisplayName = "Account detail should show each category of inventory items in the order the server gives them")]
    public void Test17()
    {
        Given("the account has an alloy, Echo Seed, Salamando Copper, a tome, and an item in a future category");
        var withMaterials = new AccountBalanceSummary(UserId, "Quilta", 1200, 80)
        {
            InventoryItems =
            [
                new InventoryItemSummary(1044001, "Salamando Copper", "Elemental crystals", 7, 99999, true),
                new InventoryItemSummary(1030001, "Echo Seed", "Echo materials", 0, 99999, true),
                new InventoryItemSummary(1050001, "Altena Alloy (S)", "Altena Alloys", 12, 99999, true),
                new InventoryItemSummary(9900001, "Future Token", "Future materials", 1, 99999, true),
                new InventoryItemSummary(1020001, "Experience Tome (S)", "Experience Tomes", 50, 99999, true),
            ],
        };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(withMaterials) });

        When("I show the account detail page");
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the returned categories in the order the server gave, and a separate editor for each material");
        screen.Section("Inventory items").Headings
            .Should().Equal("Inventory items", "Elemental crystals", "Echo materials", "Altena Alloys", "Future materials", "Experience Tomes");
        screen.Section("Altena Alloy (S)").Text.Should().Contain("Altena Alloy (S)").And.Contain("Current: 12");
        screen.Section("Echo Seed").Text.Should().Contain("Echo Seed").And.Contain("Current: 0");
        screen.Field("New Echo Seed balance").Value.Should().Be("0");
        screen.Section("Salamando Copper").Text.Should().Contain("Salamando Copper").And.Contain("Current: 7");
        screen.Field("New Salamando Copper balance").Value.Should().Be("7");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Release Celebration Harvest balance", "3000");

        When("I save the harvest balance");
        screen.Press("Save Release Celebration Harvest");

        Then("I expect an actionable error and my unsaved input to remain");
        screen.Alert.Should().Be(expectedMessage);
        screen.Field("New Release Celebration Harvest balance").Value.Should().Be("3000");
        screen.Status.Should().BeNull();
    }

    [Theory(DisplayName = "Account detail should show the server reason or a retry message when saving an inventory item returns ")]
    [InlineData(HttpStatusCode.BadRequest, "Item limit exceeded.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Could not save this balance. Is the API running?")]
    public void Test19(HttpStatusCode status, string expectedMessage)
    {
        Given("the account has a tome and the API refuses the change");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithInventoryItems()),
            SetInventoryItem = (_, _, _) => throw new HttpRequestException("Item limit exceeded.", null, status),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Experience Tome (S) balance", "9999");

        When("I save the tome balance");
        screen.Press("Save Experience Tome (S)");

        Then("I expect an actionable error for that item and my unsaved input to remain");
        screen.Section("Experience Tome (S)").Alert.Should().Be(expectedMessage);
        screen.Field("New Experience Tome (S) balance").Value.Should().Be("9999");
        screen.Status.Should().BeNull();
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a connection hint and no editable balances");
        screen.Alert.Should().Contain("Could not load the account");
        screen.Buttons.Should().BeEmpty();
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Lucre balance", "2400");

        When("I save Lucre");
        screen.Press("Save Lucre");

        Then("I expect a retry hint and my unsaved amount to remain");
        screen.Alert.Should().Be("Could not save this balance. Is the API running?");
        screen.Field("New Lucre balance").Value.Should().Be("2400");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect a placeholder instead of an empty identity");
        screen.Text.Should().Contain("(not named yet)");
    }

    [Fact(DisplayName = "Account detail should show distinct normal and High Level EP balances with release status")]
    public void Test23()
    {
        Given("the account has two kinds of EP for one story event");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(WithEventPoints()) });

        When("I open the account page");
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        Then("I expect the active normal EP selected and High Level EP identified separately");
        screen.Field("Event and difficulty").Choices.Should().Equal(
            "EP (Trail to the Toughest) · 1,548 · id 401020011 · Available now",
            "High Level EP (Trail to the Toughest) · 0 · id 401020012 · Not currently available");
        screen.Field("Event and difficulty").Value.Should().StartWith("EP (Trail to the Toughest)");
        screen.Section("Event points (EP)").Text.Should().Contain("1,548").And.Contain("999,999,999");
        screen.Field("New EP (Trail to the Toughest) balance").Value.Should().Be("1548");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Choose("Event and difficulty", "High Level EP (Trail to the Toughest)");
        screen.Type("New High Level EP (Trail to the Toughest) balance", "9999");

        When("I save the selected EP balance");
        screen.Press("Save High Level EP (Trail to the Toughest)");

        Then("I expect a guarded request for only High Level EP and fresh balances");
        calls.Should().Equal((401020012, new AccountBalanceChange(0, 9999)));
        screen.Section("Event points (EP)").Text.Should().Contain("9,999");
        screen.Section("Event points (EP)").Status.Should().Be("High Level EP (Trail to the Toughest) set to 9,999.");
        screen.Field("Event and difficulty").Choices.Should().Contain(choice => choice.StartsWith("EP (Trail to the Toughest) · 1,548"));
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New EP (Trail to the Toughest) balance", invalidAmount);

        When("I try to save the EP balance");
        screen.Press("Save EP (Trail to the Toughest)");

        Then("I expect a limit message without an API request");
        calls.Should().Be(0);
        screen.Section("Event points (EP)").Alert.Should().Be("Enter a whole number from 0 to 999,999,999.");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New EP (Trail to the Toughest) balance", "9999");

        When("I save from the stale page");
        screen.Press("Save EP (Trail to the Toughest)");

        Then("I expect the current EP and a retry message");
        loads.Should().Be(2);
        screen.Section("Event points (EP)").Alert.Should().Contain("changed since the page loaded");
        screen.Field("New EP (Trail to the Toughest) balance").Value.Should().Be("1600");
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New EP (Trail to the Toughest) balance", "9999");

        When("I save EP");
        screen.Press("Save EP (Trail to the Toughest)");

        Then("I expect an actionable error while my draft stays visible");
        screen.Section("Event points (EP)").Alert.Should().Be(expectedMessage);
        screen.Field("New EP (Trail to the Toughest) balance").Value.Should().Be("9999");
    }

    [Fact(DisplayName = "Account detail should show that a player disappeared during a stale EP save")]
    public void Test28()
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New EP (Trail to the Toughest) balance", "9999");

        When("I save from the stale page");
        screen.Press("Save EP (Trail to the Toughest)");

        Then("I expect the account-not-enrolled message instead of an obsolete EP editor");
        loads.Should().Be(2);
        screen.Alert.Should().Be("This account has no enrolled player.");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Account detail should select a remaining event when the saved EP disappears from the catalog")]
    public void Test29()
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Choose("Event and difficulty", "High Level EP (Trail to the Toughest)");
        screen.Type("New High Level EP (Trail to the Toughest) balance", "9999");

        When("I save High Level EP and the API no longer lists that event");
        screen.Press("Save High Level EP (Trail to the Toughest)");

        Then("I expect the remaining event selected with its own current amount");
        screen.Field("Event and difficulty").Value.Should().StartWith("EP (Trail to the Toughest)");
        screen.Field("New EP (Trail to the Toughest) balance").Value.Should().Be("1548");
    }

    [Fact(DisplayName = "Account detail should keep the conflict message on screen while a slow API reloads the balances")]
    public async Task Test30()
    {
        Given("Lucre changed after the page loaded, and the API takes a while to answer the reload");
        var reload = new TaskCompletionSource<AccountBalanceSummary>();
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => ++loads == 1 ? Task.FromResult(Initial) : reload.Task,
            SetLucre = (_, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Lucre balance", "2400");
        var save = screen.PressAsync("Save Lucre");

        When("the API answers the reload");
        reload.SetResult(new AccountBalanceSummary(UserId, "Quilta", 1500, 80));
        await save;

        Then("I expect the conflict message beside the current amount");
        screen.Alert.Should().Contain("changed since the page loaded");
        screen.Field("New Lucre balance").Value.Should().Be("1500");
    }

    [Fact(DisplayName = "Account detail should keep every editor closed while a balance is being saved")]
    public async Task Test31()
    {
        Given("the API takes a while to save Lucre");
        var response = new TaskCompletionSource<AccountBalanceSummary>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetLucre = (_, _) => response.Task,
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Lucre balance", "2400");

        When("I save Lucre");
        var save = screen.PressAsync("Save Lucre");

        Then("I expect the other editors disabled until the save ends");
        screen.Field("New Free Spirit Crystals balance").IsEnabled.Should().BeFalse();
        screen.Field("Event and difficulty").IsEnabled.Should().BeFalse();
        response.SetResult(WithEventPoints());
        await save;
        screen.Field("New Free Spirit Crystals balance").IsEnabled.Should().BeTrue();
    }

    [Fact(DisplayName = "Account detail should keep an amount typed in one editor when another one is saved")]
    public void Test32()
    {
        Given("new Lucre and crystal amounts are typed, and neither is saved");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial),
            SetLucre = (_, _) => Task.FromResult(new AccountBalanceSummary(UserId, "Quilta", 2400, 80)),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Free Spirit Crystals balance", "200");
        screen.Type("New Lucre balance", "2400");

        When("I save Lucre");
        screen.Press("Save Lucre");

        Then("I expect the typed crystal amount to remain");
        screen.Field("New Free Spirit Crystals balance").Value.Should().Be("200");
    }

    [Fact(DisplayName = "Account detail should clear the last message when another event is chosen")]
    public void Test33()
    {
        Given("an EP balance was just saved");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithEventPoints()),
            SetEventPoints = (_, _, _) => Task.FromResult(WithEventPoints(normal: 9999)),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New EP (Trail to the Toughest) balance", "9999");
        screen.Press("Save EP (Trail to the Toughest)");

        When("I choose the other difficulty");
        screen.Choose("Event and difficulty", "High Level EP (Trail to the Toughest)");

        Then("I expect its own amount and no message about the first one");
        screen.Field("New High Level EP (Trail to the Toughest) balance").Value.Should().Be("0");
        screen.Section("Event points (EP)").Status.Should().BeNull();
        screen.Section("Event points (EP)").Text.Should().Contain("No EP Trader takes these points");
    }

    [Fact(DisplayName = "Account detail should keep the import message on screen while a slow API reloads the balances")]
    public async Task Test34()
    {
        Given("a player export is ready to import, and the API takes a while to answer the reload");
        var reload = new TaskCompletionSource<AccountBalanceSummary>();
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => ++loads == 1 ? Task.FromResult(Initial) : reload.Task,
            ImportPlayer = (_, _) => Task.FromResult(new AccountPlayerImportSummary(UserId, "Randi")),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(
            """{"formatVersion":1,"sourceUserId":1000002,"playerName":"Randi","player":{"name":"Randi"},"sha256":"00"}""", "randi.json"));
        screen.Type("Type destination User ID 1000001 to confirm", "1000001");
        var import = screen.PressAsync("Import player data");

        When("the API answers the reload");
        reload.SetResult(new AccountBalanceSummary(UserId, "Randi", 5000, 80));
        await import;

        Then("I expect the import message beside the imported balances");
        screen.Section("Export or import player data").Status.Should().Contain("Imported Randi");
        screen.Field("New Lucre balance").Value.Should().Be("5000");
    }

    [Fact(DisplayName = "Account detail should keep the order of the events after a save, so the chosen event stays the one shown")]
    public void Test35()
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
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Choose("Event and difficulty", "Ranking EP");
        screen.Type("New Ranking EP balance", "1234");

        When("I save the last event's EP");
        screen.Press("Save Ranking EP");

        Then("I expect the points held when the page loaded first, and the rest where they were");
        screen.Field("Event and difficulty").Choices.Select(choice => choice.Split(" · ")[0])
            .Should().Equal("High Level EP (Deviant Fruit)", "EP (Deviant Fruit)", "Ranking EP");
        screen.Field("Event and difficulty").Value.Should().StartWith("Ranking EP · 1,234");
    }

    [Fact(DisplayName = "Account detail should show and save Spell Shards without changing another balance")]
    public void Test36()
    {
        Given("the player has 123 Spell Shards and the API accepts an edit");
        var changes = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithSpellShards(123)),
            SetSpellShards = (_, change) =>
            {
                changes.Add(change);
                return Task.FromResult(WithSpellShards(9999));
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Field("New Spell Shards balance").Value.Should().Be("123");
        screen.Type("New Spell Shards balance", "9999");

        When("I save Spell Shards");
        screen.Press("Save Spell Shards");

        Then("I expect a guarded shard edit and refreshed balances");
        changes.Should().Equal(new AccountBalanceChange(123, 9999));
        screen.Field("New Spell Shards balance").Value.Should().Be("9999");
        screen.Field("New Lucre balance").Value.Should().Be("1200");
        screen.Section("Set Spell Shards").Status.Should().Be("Spell Shards set to 9,999.");
    }

    [Fact(DisplayName = "Account detail should reload Spell Shards after a concurrent change")]
    public void Test37()
    {
        Given("the player's shard balance changes after the page loads");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? WithSpellShards(123) : WithSpellShards(200)),
            SetSpellShards = (_, _) => throw new HttpRequestException("Stale amount", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Spell Shards balance", "9999");

        When("I save the old shard balance");
        screen.Press("Save Spell Shards");

        Then("I expect the current shard amount and a retry message");
        loads.Should().Be(2);
        screen.Section("Set Spell Shards").Alert.Should().Contain("changed since the page loaded");
        screen.Field("New Spell Shards balance").Value.Should().Be("200");
    }

    [Fact(DisplayName = "Account detail should show both SP Fillers and save one without changing the other")]
    public void Test38()
    {
        Given("the player has three small SP Fillers and no large ones");
        static AccountBalanceSummary WithSpFillers(int large) => new(UserId, "Quilta", 1200, 80)
        {
            InventoryItems =
            [
                new InventoryItemSummary(1062001, "SP Filler (S)", "AP and SP Fillers", 3, 99999, true),
                new InventoryItemSummary(1062002, "SP Filler (L)", "AP and SP Fillers", large, 99999, true),
            ],
        };

        var changes = new List<(long ItemId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithSpFillers(0)),
            SetInventoryItem = (_, itemId, change) =>
            {
                changes.Add((itemId, change));
                return Task.FromResult(WithSpFillers(9999));
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Section("Inventory items").Headings.Should().Equal("Inventory items", "AP and SP Fillers");
        screen.Field("New SP Filler (S) balance").Value.Should().Be("3");
        screen.Type("New SP Filler (L) balance", "9999");

        When("I save the large SP Filler balance");
        screen.Press("Save SP Filler (L)");

        Then("I expect only the large filler request and refreshed balances");
        changes.Should().Equal((1062002, new AccountBalanceChange(0, 9999)));
        screen.Field("New SP Filler (S) balance").Value.Should().Be("3");
        screen.Field("New SP Filler (L) balance").Value.Should().Be("9999");
    }

    [Fact(DisplayName = "Account detail should save a player name without submitting pending stamina")]
    public void Test39()
    {
        Given("a name edit and pending stamina");
        var saved = new List<AccountNameChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial with { Stamina = 30, StaminaLimit = 999 }),
            SetName = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(Initial with { Name = "Rion", Stamina = 30, StaminaLimit = 999 });
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Stamina balance", "72");
        screen.Type("New player name", " Rion ");

        When("I save the name");
        screen.Press("Save player name");

        Then("I expect the trimmed name and pending stamina");
        saved.Should().Equal(new AccountNameChange("Quilta", " Rion "));
        screen.Field("New player name").Value.Should().Be("Rion");
        screen.Field("New Stamina balance").Value.Should().Be("72");
        screen.Status.Should().Contain("Player name saved");
    }

    [Theory(DisplayName = "Account detail should save through the inventory editor for ")]
    [InlineData("Curious Cookie", 1100004)]
    [InlineData("Ample Incense", 1100001)]
    public void Test40(string name, long id)
    {
        Given("both boost items in the account inventory");
        var saved = new List<(long ItemId, AccountBalanceChange Change)>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(WithInventoryItems()),
            SetInventoryItem = (_, itemId, change) =>
            {
                saved.Add((itemId, change));
                return Task.FromResult(WithInventoryItems());
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type($"New {name} balance", "25");

        When("I save the selected boost");
        screen.Press($"Save {name}");

        Then("I expect only its inventory balance to be submitted with the original amount");
        saved.Should().Equal((id, new AccountBalanceChange(5, 25)));
    }

    [Theory(DisplayName = "Account detail should save only the requested balance for ")]
    [InlineData("Stamina", 30)]
    [InlineData("Event stamina", 40)]
    public void Test41(string field, int expected)
    {
        Given("a player with two stamina bars and a pending name change");
        var account = Initial with { Stamina = 30, EventStamina = 40, StaminaLimit = 999, EventStaminaLimit = 999 };
        var saved = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(account),
            SetStamina = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(account with { Stamina = change.Amount });
            },
            SetEventStamina = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(account with { EventStamina = change.Amount });
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New player name", "Rion");
        screen.Type($"New {field} balance", "123");

        When("I save one stamina bar");
        screen.Press($"Save {field}");

        Then("I expect only that bar to change");
        saved.Should().Equal(new AccountBalanceChange(expected, 123));
        screen.Field("New player name").Value.Should().Be("Rion");
        screen.Section($"Set {field.ToLowerInvariant()}").Text.Should().Contain("Current: 123");
    }

    [Fact(DisplayName = "Account detail should reload a name changed by another session")]
    public void Test42()
    {
        Given("a stale name");
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? Initial : Initial with { Name = "Rion" }),
            SetName = (_, _) => throw new HttpRequestException("Stale name", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New player name", "Other");

        When("I submit the outdated change");
        screen.Press("Save player name");

        Then("I expect the latest name and a conflict message");
        screen.Field("New player name").Value.Should().Be("Rion");
        screen.Alert.Should().Contain("player name changed");
    }

    [Theory(DisplayName = "Account detail should disable saving a player name that is ")]
    [InlineData("empty", "")]
    [InlineData("blank", "   ")]
    [InlineData("unchanged after trimming", " Quilta ")]
    public void Test43(string _, string name)
    {
        Given("a player with a name");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Account = _ => Task.FromResult(Initial) });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));

        When("I type the proposed name");
        screen.Type("New player name", name);

        Then("I expect the save button to stay disabled");
        screen.EnabledButtons.Should().NotContain("Save player name");
    }

    [Fact(DisplayName = "Account detail should keep a typed stamina when stamina recovers while another balance is saved, and send the amount first shown")]
    public void Test44()
    {
        Given("a typed stamina, and a Lucre save that answers with one more stamina");
        var saved = new List<AccountBalanceChange>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(Initial with { Stamina = 10, StaminaLimit = 999 }),
            SetLucre = (_, change) => Task.FromResult(Initial with { Lucre = change.Amount, Stamina = 11, StaminaLimit = 999 }),
            SetStamina = (_, change) =>
            {
                saved.Add(change);
                return Task.FromResult(Initial with { Stamina = change.Amount, StaminaLimit = 999 });
            },
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Stamina balance", "200");
        screen.Type("New Lucre balance", "777");
        screen.Press("Save Lucre");
        screen.Field("New Stamina balance").Value.Should().Be("200");

        When("I save the stamina");
        screen.Press("Save Stamina");

        Then("I expect the typed amount saved against the stamina I saw");
        saved.Should().Equal(new AccountBalanceChange(10, 200));
        screen.Field("New Stamina balance").Value.Should().Be("200");
        screen.Section("Set stamina").Text.Should().Contain("Current: 200");
    }

    [Fact(DisplayName = "Account detail should show the latest balance after a conflict, even when another save had already loaded it")]
    public void Test45()
    {
        Given("a typed Lucre amount, and a stamina save that answers with Lucre the player earned meanwhile");
        var latest = Initial with { Lucre = 5000, Stamina = 10, StaminaLimit = 999 };
        var loads = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = _ => Task.FromResult(++loads == 1 ? Initial with { Stamina = 10, StaminaLimit = 999 } : latest),
            SetStamina = (_, change) => Task.FromResult(latest with { Stamina = change.Amount }),
            SetLucre = (_, _) => throw new HttpRequestException("Stale", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountDetail>(parameters => parameters.Add(page => page.UserId, UserId));
        screen.Type("New Lucre balance", "777");
        screen.Type("New Stamina balance", "20");
        screen.Press("Save Stamina");

        When("I save the Lucre");
        screen.Press("Save Lucre");

        Then("I expect the refusal and the latest Lucre");
        screen.Alert.Should().Contain("This balance changed");
        screen.Field("New Lucre balance").Value.Should().Be("5000");
    }
}
