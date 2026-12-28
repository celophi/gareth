using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class GiftsTests : BunitContext
{
    private static readonly GiftOptions Options = new(
        [
            new(GiftKind.SpiritCrystals, 0, "Spirit Crystals", "Spirit Crystals", 1000000),
            new(GiftKind.Item, 1020001, "Experience Tome (S)", "Experience Tomes", 99999),
            new(GiftKind.Item, 1120001, "Health Serum", "Serums", 500),
            new(GiftKind.Ally, 100101, "Isabella", "5★", 10),
            new(GiftKind.Ally, 100102, "Randi", "4★", 10),
        ],
        [new(430000000002, "Reward"), new(430000900000, "Issue resolved")]);

    private readonly IReadOnlyList<AccountSummary> _players =
    [
        PlayerNamed(1000001, "Quilta"),
        PlayerNamed(1000002, null),
        PlayerNamed(null, null),
    ];

    private readonly List<(long? To, GiftSending Gift)> _sent = [];

    private GiftDelivery _delivery = new(1, []);

    [Fact(DisplayName = "Gifts page should offer everyone and each player, the kinds of gift, and the reasons the game can show")]
    public void Test1()
    {
        Given("two players who started the game, and one who did not");
        Services.AddSingleton<IGarethApiClient>(Api());

        When("I show the gifts page");
        var screen = this.Show<Gifts>();

        Then("I expect everyone chosen first, and only those who can get a gift");
        screen.Field("To").Value.Should().Be("Everyone (2)");
        screen.Field("To").Choices.Should().Equal("Everyone (2)", "Quilta · 1000001", "(not named yet) · 1000002");
        screen.Field("Kind").Choices.Should().Equal("Spirit Crystals", "Item", "Ally");
        screen.Field("Reason shown in the game").Choices.Should().Equal("Reward", "Issue resolved");
        screen.Buttons.Should().Equal("Send gift");
    }

    [Fact(DisplayName = "Gifts page should send the chosen item to the chosen player at once and confirm it")]
    public void Test2()
    {
        Given("25 Health Serums for Quilta because an issue was resolved");
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();
        screen.Choose("To", "Quilta");
        screen.Choose("Kind", "Item");
        screen.Choose("Item", "Health Serum");
        screen.Type("How many (up to 500)", "25");
        screen.Choose("Reason shown in the game", "Issue resolved");

        When("I send it");
        screen.Press("Send gift");

        Then("I expect that gift sent to Quilta only, and confirmed");
        _sent.Should().Equal((1000001L, new GiftSending(GiftKind.Item, 1120001, 25, 430000900000)));
        screen.Status.Should().Be("Sent 25 × Health Serum to Quilta · 1000001.");
    }

    [Fact(DisplayName = "Gifts page should ask before sending to everyone, with cancel where the send button was")]
    public void Test3()
    {
        Given("a gift for everyone");
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();

        When("I send it");
        screen.Press("Send gift");

        Then("I expect nothing sent yet, and to be asked");
        _sent.Should().BeEmpty();
        screen.Buttons.Should().Equal("Cancel", "Send to all 2 players");
    }

    [Fact(DisplayName = "Gifts page should send to everyone once the operator confirms")]
    public void Test4()
    {
        Given("3,000 crystals for everyone, asked about");
        _delivery = new GiftDelivery(2, []);
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();
        screen.Type("How many (up to 1,000,000)", "3000");
        screen.Press("Send gift");

        When("I confirm");
        screen.Press("Send to all 2 players");

        Then("I expect one gift to everyone, and the number of players reached");
        _sent.Should().Equal((null, new GiftSending(GiftKind.SpiritCrystals, 0, 3000, 430000000002)));
        screen.Status.Should().Be("Sent 3,000 × Spirit Crystals to 2 players.");
        screen.Buttons.Should().Equal("Send gift");
    }

    [Fact(DisplayName = "Gifts page should send nothing when the operator cancels")]
    public void Test5()
    {
        Given("a gift for everyone, asked about");
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();
        screen.Press("Send gift");

        When("I cancel");
        screen.Press("Cancel");

        Then("I expect nothing sent, and to be back at the start");
        _sent.Should().BeEmpty();
        screen.Buttons.Should().Equal("Send gift");
    }

    [Fact(DisplayName = "Gifts page should ask again when the gift changes after asking")]
    public void Test6()
    {
        Given("a gift for everyone, asked about");
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();
        screen.Press("Send gift");

        When("I change the kind of gift");
        screen.Choose("Kind", "Ally");

        Then("I expect the first ally chosen, its own limit, and the question gone");
        screen.Field("Ally").Value.Should().Be("Isabella");
        screen.Field("Ally").Choices.Should().Equal("Isabella", "Randi");
        screen.Field("How many (up to 10)").Value.Should().Be("1");
        screen.Buttons.Should().Equal("Send gift");
    }

    [Fact(DisplayName = "Gifts page should name the players a gift for everyone did not reach")]
    public void Test7()
    {
        Given("the server misses one player");
        _delivery = new GiftDelivery(1, [1000002]);
        Services.AddSingleton<IGarethApiClient>(Api());
        var screen = this.Show<Gifts>();
        screen.Press("Send gift");

        When("I confirm");
        screen.Press("Send to all 2 players");

        Then("I expect the missed player named");
        screen.Status.Should().Be("Sent 1 × Spirit Crystals to 1 player. It did not reach 1000002: send it to them again.");
    }

    [Theory(DisplayName = "Gifts page should choose the player the address names when they ")]
    [InlineData("are on the server", "gifts?to=1000001", "Quilta · 1000001")]
    [InlineData("are not on the server", "gifts?to=1999999", "Everyone (2)")]
    public void Test8(string _, string address, string expectedRecipient)
    {
        Given("the address of a player's gift page");
        Services.AddSingleton<IGarethApiClient>(Api());
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        When("I show the gifts page");
        var screen = this.Show<Gifts>();

        Then("I expect them chosen, or everyone");
        screen.Field("To").Value.Should().Be(expectedRecipient);
    }

    [Fact(DisplayName = "Gifts page should show the server's reason when it refuses a gift")]
    public void Test9()
    {
        Given("the server refuses the gift");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Accounts = () => Task.FromResult(_players),
            GiftOptions = () => Task.FromResult(Options),
            SendGift = (_, _) => throw new HttpRequestException("This gift cannot be sent.", null, HttpStatusCode.BadRequest),
        });
        var screen = this.Show<Gifts>();
        screen.Choose("To", "Quilta");

        When("I send it");
        screen.Press("Send gift");

        Then("I expect the reason as an alert, and the button usable again");
        screen.Alert.Should().Be("This gift cannot be sent.");
        screen.EnabledButtons.Should().Equal("Send gift");
    }

    [Fact(DisplayName = "Gifts page should say there is nobody to send to when no player has started the game")]
    public void Test10()
    {
        Given("an account that has not started the game");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Accounts = () => Task.FromResult<IReadOnlyList<AccountSummary>>([PlayerNamed(null, null)]),
            GiftOptions = () => Task.FromResult(Options),
        });

        When("I show the gifts page");
        var screen = this.Show<Gifts>();

        Then("I expect to be told, and nothing to press");
        screen.Text.Should().Contain("There is nobody to send a gift to yet.");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Gifts page should alert when the api is unreachable")]
    public void Test11()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the gifts page");
        var screen = this.Show<Gifts>();

        Then("I expect an alert saying the gifts could not be loaded");
        screen.Alert.Should().Contain("Could not load the gifts");
    }

    [Fact(DisplayName = "Gifts page should announce that it is loading when the api has not responded yet")]
    public void Test12()
    {
        Given("the api has not responded yet");
        var response = new TaskCompletionSource<IReadOnlyList<AccountSummary>>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Accounts = () => response.Task });

        When("I show the gifts page");
        var screen = this.Show<Gifts>();

        Then("I expect a loading status");
        screen.Status.Should().Be("Loading gifts…");
    }

    private static AccountSummary PlayerNamed(long? userId, string? name) =>
        new(userId, $"x-{userId}", $"uuid-{userId}", name, new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    private StubGarethApiClient Api() => new()
    {
        Accounts = () => Task.FromResult(_players),
        GiftOptions = () => Task.FromResult(Options),
        SendGift = (userId, gift) => DeliverAsync(userId, gift),
        SendGiftToEveryone = gift => DeliverAsync(null, gift),
    };

    private Task<GiftDelivery> DeliverAsync(long? to, GiftSending gift)
    {
        _sent.Add((to, gift));

        return Task.FromResult(_delivery);
    }
}
