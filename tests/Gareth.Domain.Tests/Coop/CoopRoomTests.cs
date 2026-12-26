using Gareth.Domain.Coop;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Coop;

public class CoopRoomTests
{
    private const long ChapterId = 210038001105;

    private static readonly AccountNumber Host = AccountNumber.From(Defaults.AccountNumber);
    private static readonly AccountNumber Riesz = AccountNumber.From(2);
    private static readonly AccountNumber Duran = AccountNumber.From(3);
    private static readonly AccountNumber Angela = AccountNumber.From(4);

    private static readonly CoopRoomSettings Settings = new(false, 0, false, true, "Let's go");

    [Fact(DisplayName = "Coop room should open with the host, no guests, and checked in at the moment it opened")]
    public void Test1()
    {
        When("I open a room with an over long message and a negative level");
        var room = CoopRoom.Open(
            "room-1",
            12345678,
            new CoopRoomOpening(ChapterId, Settings with { MinCharacterLevel = -3, Message = new string('a', 120) }, "photon") { ApplicationVersion = "1.13.1" },
            HostCard(),
            3,
            Defaults.UtcNow);

        Then("I expect an open room with tidied settings, opened and checked in now");
        room.Status.Should().Be(CoopRoomStatus.Open);
        room.Settings.Message.Should().HaveLength(CoopRoomSettings.LongestMessage);
        room.Settings.MinCharacterLevel.Should().Be(0);
        room.Guests.Should().BeEmpty();
        room.Kicked.Should().BeEmpty();
        room.OpenedAt.Should().Be(Defaults.UtcNow);
        room.CheckedInAt.Should().Be(Defaults.UtcNow);
        room.PlayedAt.Should().BeNull();
        room.ApplicationVersion.Should().Be("1.13.1");
    }

    [Theory(DisplayName = "Coop room should be alive while open or playing and checked in within a minute, when ")]
    [InlineData("open and just checked in", CoopRoomStatus.Open, 0, true)]
    [InlineData("playing and checked in a minute ago", CoopRoomStatus.Play, 60, true)]
    [InlineData("open and quiet for just over a minute", CoopRoomStatus.Open, 61, false)]
    [InlineData("closed", CoopRoomStatus.Close, 0, false)]
    public void Test2(string _, CoopRoomStatus status, int quietSeconds, bool isAlive)
    {
        Given("a room in the given state");
        var room = Room() with { Status = status, CheckedInAt = Defaults.UtcNow.AddSeconds(-quietSeconds) };

        When("I ask whether it is alive now");
        var alive = room.IsAliveAt(Defaults.UtcNow);

        Then("I expect the answer for that state");
        alive.Should().Be(isAlive);
    }

    [Fact(DisplayName = "Coop room should be listed for a player who may join it")]
    public void Test3()
    {
        Given("an open room with one guest of two");
        var room = Room() with { Guests = [new CoopRoomGuest(Riesz, 1)] };

        When("I ask whether Duran sees it");
        var isListed = room.IsListedFor(Duran, Defaults.UtcNow);

        Then("I expect it listed");
        isListed.Should().BeTrue();
    }

    [Theory(DisplayName = "Coop room should not be listed when ")]
    [InlineData("it needs a room number")]
    [InlineData("it is full")]
    [InlineData("the player was kicked")]
    [InlineData("the player is its host")]
    [InlineData("it is playing")]
    public void Test4(string reason)
    {
        Given("a room the player may not join for the given reason");
        var room = reason switch
        {
            "it needs a room number" => Room() with { Settings = Settings with { NeedsNumber = true } },
            "it is full" => Room() with { Guests = [new CoopRoomGuest(Riesz, 1), new CoopRoomGuest(Angela, 2)] },
            "the player was kicked" => Room() with { Kicked = [Duran] },
            "the player is its host" => Room() with { Host = HostCard() with { Number = Duran } },
            _ => Room() with { Status = CoopRoomStatus.Play },
        };

        When("I ask whether Duran sees it");
        var isListed = room.IsListedFor(Duran, Defaults.UtcNow);

        Then("I expect it not listed");
        isListed.Should().BeFalse();
    }

    [Fact(DisplayName = "Coop room should admit a player who has cleared the quest to a room for clearers")]
    public void Test5()
    {
        Given("a room for players who cleared its quest");
        var room = Room() with { Settings = Settings with { IsCleared = true } };

        When("Duran, who has cleared it, joins");
        var admitted = room.Admit(Duran, true, Defaults.UtcNow);

        Then("I expect Duran added as a guest in seat 1");
        admitted.Guests.Should().Equal(new CoopRoomGuest(Duran, 1));
    }

    [Fact(DisplayName = "Coop room should admit its host back without other checks")]
    public void Test6()
    {
        Given("a full playing room");
        var room = Room() with { Status = CoopRoomStatus.Play, Guests = [new CoopRoomGuest(Riesz, 1), new CoopRoomGuest(Angela, 2)] };

        When("the host joins it");
        var admitted = room.Admit(Host, false, Defaults.UtcNow);

        Then("I expect the room");
        admitted.Should().BeSameAs(room);
    }

    [Fact(DisplayName = "Coop room should refuse the kicked before saying the room is playing")]
    public void Test7()
    {
        Given("a playing room that kicked Duran");
        var room = Room() with { Status = CoopRoomStatus.Play, Kicked = [Duran] };

        When("Duran joins");
        var join = () => room.Admit(Duran, true, Defaults.UtcNow);

        Then("I expect the kicked refusal");
        join.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.CoopRoomKicked);
    }

    [Fact(DisplayName = "Coop room should take the host's change, keeping the host's number and leaving out the host and repeats from the guests")]
    public void Test8()
    {
        Given("an open room");
        var room = Room();

        When("the host sends itself, Riesz twice, Duran and Angela as guests, and kicks itself and Angela");
        var changed = room.Change(
            Host,
            Change(CoopRoomStatus.Open) with
            {
                Host = HostCard() with { Number = Angela, Name = "Renamed" },
                Guests = [new(Host, 0), new(Riesz, 1), new(Riesz, 2), new(Duran, 2), new(Angela, 3)],
                Kicked = [Host, Angela, Angela],
            },
            Defaults.UtcNow.AddSeconds(10));

        Then("I expect two guests, one kick, the new host card under the host's own number, and checked in now");
        changed.Guests.Should().Equal(new CoopRoomGuest(Riesz, 1), new CoopRoomGuest(Duran, 2));
        changed.Kicked.Should().Equal(Angela);
        changed.Host.Number.Should().Be(Host);
        changed.Host.Name.Should().Be("Renamed");
        changed.CheckedInAt.Should().Be(Defaults.UtcNow.AddSeconds(10));
    }

    [Fact(DisplayName = "Coop room should keep the time its battle first started")]
    public void Test9()
    {
        Given("a room that started playing earlier");
        var room = Room() with { Status = CoopRoomStatus.Play, PlayedAt = Defaults.UtcNow.AddSeconds(-30) };

        When("the host sends it as playing again");
        var changed = room.Change(Host, Change(CoopRoomStatus.Play), Defaults.UtcNow);

        Then("I expect the first start time kept");
        changed.PlayedAt.Should().Be(Defaults.UtcNow.AddSeconds(-30));
    }

    [Fact(DisplayName = "Coop room should keep its status when the change has no status")]
    public void Test10()
    {
        Given("a playing room");
        var room = Room() with { Status = CoopRoomStatus.Play };

        When("the host sends no status");
        var changed = room.Change(Host, Change(CoopRoomStatus.None), Defaults.UtcNow);

        Then("I expect the room still playing");
        changed.Status.Should().Be(CoopRoomStatus.Play);
    }

    [Fact(DisplayName = "Coop room should let a member who was not kicked play its chapter")]
    public void Test11()
    {
        Given("a room");
        var room = Room();

        When("Riesz starts its chapter");
        var start = () => room.EnsurePlayable(Riesz, ChapterId);

        Then("I expect no refusal");
        start.Should().NotThrow();
    }

    [Fact(DisplayName = "Coop room should seat a new guest in the first free seat, last in the list")]
    public void Test12()
    {
        Given("a room whose guest sits in seat 2");
        var room = Room() with { Guests = [new CoopRoomGuest(Riesz, 2)] };

        When("Duran joins");
        var admitted = room.Admit(Duran, false, Defaults.UtcNow);

        Then("I expect Duran after Riesz, in seat 1");
        admitted.Guests.Should().Equal(new CoopRoomGuest(Riesz, 2), new CoopRoomGuest(Duran, 1));
    }

    [Fact(DisplayName = "Coop room should move a returning guest to the end of the list without other checks")]
    public void Test13()
    {
        Given("a full playing room where Riesz is the first guest");
        var room = Room() with { Status = CoopRoomStatus.Play, Guests = [new CoopRoomGuest(Riesz, 1), new CoopRoomGuest(Angela, 2)] };

        When("Riesz joins again");
        var admitted = room.Admit(Riesz, false, Defaults.UtcNow);

        Then("I expect Riesz last, keeping seat 1");
        admitted.Guests.Should().Equal(new CoopRoomGuest(Angela, 2), new CoopRoomGuest(Riesz, 1));
    }

    [Fact(DisplayName = "Coop room should hand the room to a guest who sends itself as the host after the host leaves")]
    public void Test14()
    {
        Given("a room where Riesz and Duran are guests");
        var room = Room() with { Guests = [new CoopRoomGuest(Riesz, 1), new CoopRoomGuest(Duran, 2)] };

        When("Riesz sends the room with itself as host and Duran as the only guest");
        var changed = room.Change(
            Riesz,
            Change(CoopRoomStatus.Open) with { Host = HostCard() with { Number = Riesz, Name = "Riesz" }, Guests = [new(Riesz, 1), new(Duran, 2)] },
            Defaults.UtcNow.AddSeconds(10));

        Then("I expect Riesz as the host with Duran left as the only guest, checked in now");
        changed.Host.Number.Should().Be(Riesz);
        changed.Host.Name.Should().Be("Riesz");
        changed.Guests.Should().Equal(new CoopRoomGuest(Duran, 2));
        changed.CheckedInAt.Should().Be(Defaults.UtcNow.AddSeconds(10));
    }

    [Theory(DisplayName = "Coop room should refuse a change from someone other than the host when ")]
    [InlineData("a guest sends someone else as the host")]
    [InlineData("a player outside the room sends itself as the host")]
    [InlineData("a kicked guest sends itself as the host")]
    public void Test15(string reason)
    {
        Given("a room where Riesz is a guest and the change for the given reason");
        var room = Room() with
        {
            Guests = [new CoopRoomGuest(Riesz, 1)],
            Kicked = reason == "a kicked guest sends itself as the host" ? [Riesz] : [],
        };
        var by = reason == "a player outside the room sends itself as the host" ? Duran : Riesz;
        var hostNumber = reason == "a guest sends someone else as the host" ? Duran : by;

        When("that player sends the change");
        var change = () => room.Change(by, Change(CoopRoomStatus.Open) with { Host = HostCard() with { Number = hostNumber } }, Defaults.UtcNow);

        Then("I expect the not host refusal");
        change.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.CoopRoomNotHost);
    }

    #region Helpers

    private static CoopRoomHost HostCard() => new(Host, "Quilta", 12, 15001010002, 600211101001, 30, 4);

    private static CoopRoom Room() => CoopRoom.Open("room-1", 12345678, new CoopRoomOpening(ChapterId, Settings, "photon"), HostCard(), 3, Defaults.UtcNow);

    private static CoopRoomChange Change(CoopRoomStatus status) => new(status, Settings, HostCard(), [], [], string.Empty);

    #endregion
}
