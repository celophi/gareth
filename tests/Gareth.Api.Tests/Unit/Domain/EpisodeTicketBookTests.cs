using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class EpisodeTicketBookTests
{
    private const long EpisodeId = 200000031003;

    private static readonly GameRegion Region = GameRegion.Europe;
    private static readonly DateTimeOffset WednesdayNoon = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private static readonly EpisodePlayLimitMasterInfo ThreeADay = new(EpisodeId, 3, PlayCountReset.Daily);
    private static readonly EpisodePlayLimitMasterInfo FiveAWeek = new(EpisodeId, 5, PlayCountReset.Weekly);
    private static readonly EpisodePlayLimitMasterInfo TwoEver = new(EpisodeId, 2, PlayCountReset.Never);

    private readonly EpisodeTicketBook _book = EpisodeTicketBook.Empty;

    [Fact(DisplayName = "Episode ticket book should use a try and remember when when a limited quest is cleared")]
    public void Test1()
    {
        When("I clear the quest once");
        var tickets = _book.Consume(ThreeADay, WednesdayNoon, Region);

        Then("I expect one try used, at that time, and two left");
        tickets.Should().BeEquivalentTo([new EpisodeTicket(EpisodeId, 1, WednesdayNoon)]);
        _book.TicketOf(EpisodeId).RemainingIn(ThreeADay, WednesdayNoon, Region).Should().Be(2);
        _book.Tickets.Should().ContainSingle();
    }

    [Fact(DisplayName = "Episode ticket book should refuse a start when every try of the day is used")]
    public void Test2()
    {
        Given("three clears today");
        for (var clear = 0; clear < 3; clear++)
        {
            _book.Consume(ThreeADay, WednesdayNoon, Region);
        }

        When("I start again");
        var start = () => _book.EnsureLeft(ThreeADay, WednesdayNoon, Region);

        Then("I expect no tries left");
        start.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.EpisodeNoTriesLeft);
    }

    [Theory(DisplayName = "Episode ticket book should count the tries used since the last reset when")]
    [MemberData(nameof(Resets))]
    public void Test3(string _, EpisodePlayLimitMasterInfo limit, DateTimeOffset later, int expectedRemaining)
    {
        Given("two clears on a Wednesday at noon");
        _book.Consume(limit, WednesdayNoon, Region);
        _book.Consume(limit, WednesdayNoon, Region);

        When("I look at the tries later");
        var remaining = _book.TicketOf(EpisodeId).RemainingIn(limit, later, Region);

        Then("I expect the tries left after any reset");
        remaining.Should().Be(expectedRemaining);
    }

    public static TheoryData<string, EpisodePlayLimitMasterInfo, DateTimeOffset, int> Resets() => new()
    {
        { "a daily quest is seen before the 4:00 day change", ThreeADay, new DateTimeOffset(2026, 12, 10, 3, 59, 0, TimeSpan.Zero), 1 },
        { "a daily quest is seen after the 4:00 day change", ThreeADay, new DateTimeOffset(2026, 12, 10, 4, 0, 0, TimeSpan.Zero), 3 },
        { "a weekly quest is seen on Sunday", FiveAWeek, new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero), 3 },
        { "a weekly quest is seen on Monday", FiveAWeek, new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero), 5 },
        { "a quest that never resets is seen a year later", TwoEver, new DateTimeOffset(2027, 12, 9, 12, 0, 0, TimeSpan.Zero), 0 },
    };

    [Fact(DisplayName = "Episode ticket book should start the count again when a try is used after a reset")]
    public void Test4()
    {
        Given("three clears on Wednesday");
        for (var clear = 0; clear < 3; clear++)
        {
            _book.Consume(ThreeADay, WednesdayNoon, Region);
        }

        When("I clear once on Thursday");
        var thursday = WednesdayNoon.AddDays(1);
        var tickets = _book.Consume(ThreeADay, thursday, Region);

        Then("I expect Thursday's single try counted");
        tickets.Should().BeEquivalentTo([new EpisodeTicket(EpisodeId, 1, thursday)]);
    }

    [Fact(DisplayName = "Episode ticket book should neither count nor list a quest without a limit")]
    public void Test5()
    {
        When("I clear a quest that has no limit, and one the game data doesn't list");
        var unlimited = _book.Consume(new EpisodePlayLimitMasterInfo(EpisodeId, 0, PlayCountReset.Daily), WednesdayNoon, Region);
        var unlisted = _book.Consume(null, WednesdayNoon, Region);

        Then("I expect no tickets, and starts always allowed");
        unlimited.Should().BeEmpty();
        unlisted.Should().BeEmpty();
        _book.Tickets.Should().BeEmpty();
        _book.TicketsFor(null).Should().BeEmpty();
        _book.Invoking(book => book.EnsureLeft(null, WednesdayNoon, Region)).Should().NotThrow();
    }

    [Fact(DisplayName = "Episode ticket book should list a limited quest's ticket even before its first try")]
    public void Test6()
    {
        When("I list the tickets of a limited quest never played");
        var tickets = _book.TicketsFor(ThreeADay);

        Then("I expect a fresh ticket");
        tickets.Should().BeEquivalentTo([EpisodeTicket.Fresh(EpisodeId)]);
    }
}
