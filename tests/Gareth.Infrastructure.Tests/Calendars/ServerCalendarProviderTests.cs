using Gareth.Domain.Calendars;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Calendars;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Tests.Calendars;

public sealed class ServerCalendarProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IGameDatabaseProvider> _databaseMock = new();

    [Fact(DisplayName = "Server calendar provider should show today's date before it loads, and when a server with players keeps none")]
    public async Task Test1()
    {
        Given("a database with players that keeps no game date");
        _databaseMock.Setup(a => a.GetCalendarAsync()).ReturnsAsync((CalendarDataModel?)null);
        _databaseMock.Setup(a => a.CountAccountsAsync()).ReturnsAsync(3);
        var provider = CreateProvider(EmptyMasterData.Directory);
        var before = provider.Calendar;

        When("I load it");
        await provider.LoadAsync();

        Then("I expect today's date both times, and kept");
        before.Should().BeSameAs(ServerCalendar.Today);
        provider.Calendar.Should().Be(ServerCalendar.Today with { Version = 1 });
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 0 && !saved.IsReplaying)), Times.Once());
    }

    [Fact(DisplayName = "Server calendar provider should load the date the database keeps, and the dates before it")]
    public async Task Test2()
    {
        Given("a database that keeps 235 weeks back, changed from 10 and today");
        _databaseMock.Setup(a => a.GetCalendarAsync()).ReturnsAsync(new CalendarDataModel { ShiftWeeks = 235, EarlierShiftWeeks = [10, 0] });
        var provider = CreateProvider(EmptyMasterData.Directory);

        When("I load it");
        await provider.LoadAsync();

        Then("I expect those dates");
        provider.Calendar.Current.Should().Be(GameCalendar.WeeksBack(235));
        provider.Calendar.Earlier.Should().Equal(GameCalendar.WeeksBack(10), GameCalendar.Today);
    }

    [Fact(DisplayName = "Server calendar provider should keep a new date in the database and show it")]
    public async Task Test3()
    {
        Given("a provider showing today");
        var provider = CreateProvider(EmptyMasterData.Directory);
        var changed = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now);

        When("I save 235 weeks back");
        var isSaved = await provider.TrySaveAsync(changed);

        Then("I expect it kept with today as the date before, and shown");
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 235 && saved.EarlierShiftWeeks.SequenceEqual(new[] { 0 }))), Times.Once());
        isSaved.Should().BeTrue();
        provider.Calendar.Should().Be(changed with { Version = 1 });
    }

    [Fact(DisplayName = "Server calendar provider should neither keep nor show a new date when the game's data cannot be read for it")]
    public async Task Test4()
    {
        Given("a provider whose master data folder is gone");
        var provider = CreateProvider(Path.Combine(AppContext.BaseDirectory, "no-game-files", "no-master-data"));

        When("I save 235 weeks back");
        var save = () => provider.TrySaveAsync(ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now));

        Then("I expect it refused, with today still kept and shown");
        await save.Should().ThrowAsync<InvalidOperationException>();
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>()), Times.Never());
        provider.Calendar.Should().BeSameAs(ServerCalendar.Today);
    }

    [Fact(DisplayName = "Server calendar provider should show the kept date when another save came first")]
    public async Task Test5()
    {
        Given("a provider showing today, and a database where someone else has just set 10 weeks back");
        var provider = CreateProvider(EmptyMasterData.Directory);
        _databaseMock.Setup(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>())).ReturnsAsync(DocumentSave.Conflict);
        _databaseMock.Setup(a => a.GetCalendarAsync()).ReturnsAsync(new CalendarDataModel { ShiftWeeks = 10, EarlierShiftWeeks = [0], Version = 1 });

        When("I save 235 weeks back");
        var isSaved = await provider.TrySaveAsync(ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now));

        Then("I expect it not saved, and their date shown, ready to change again");
        isSaved.Should().BeFalse();
        provider.Calendar.Current.Should().Be(GameCalendar.WeeksBack(10));
        provider.Calendar.Version.Should().Be(1);
    }

    [Fact(DisplayName = "Server calendar provider should start a new server in the replay, and keep that")]
    public async Task Test6()
    {
        Given("a database with no game date and no players");
        _databaseMock.Setup(a => a.GetCalendarAsync()).ReturnsAsync((CalendarDataModel?)null);
        _databaseMock.Setup(a => a.CountAccountsAsync()).ReturnsAsync(0);
        var provider = CreateProvider(EmptyMasterData.Directory);

        When("I load it");
        await provider.LoadAsync();

        Then("I expect the original launch, replaying, and kept");
        provider.Calendar.Current.Should().Be(GameCalendar.WeeksBack(241));
        provider.Calendar.IsReplaying.Should().BeTrue();
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 241 && saved.IsReplaying)), Times.Once());
    }

    [Fact(DisplayName = "Server calendar provider should load a replay as a replay")]
    public async Task Test7()
    {
        Given("a database that keeps a replay 241 weeks back");
        _databaseMock.Setup(a => a.GetCalendarAsync()).ReturnsAsync(new CalendarDataModel { ShiftWeeks = 241, IsReplaying = true });
        var provider = CreateProvider(EmptyMasterData.Directory);

        When("I load it");
        await provider.LoadAsync();

        Then("I expect it still replaying");
        provider.Calendar.IsReplaying.Should().BeTrue();
    }

    [Fact(DisplayName = "Server calendar provider should show the date another server kept first when both start on an empty database")]
    public async Task Test8()
    {
        Given("an empty database, where another server keeps 10 weeks back just before this one can");
        _databaseMock.SetupSequence(a => a.GetCalendarAsync())
            .ReturnsAsync((CalendarDataModel?)null)
            .ReturnsAsync(new CalendarDataModel { ShiftWeeks = 10, Version = 1 })
            .ReturnsAsync(new CalendarDataModel { ShiftWeeks = 10, Version = 1 });
        _databaseMock.Setup(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>())).ReturnsAsync(DocumentSave.Conflict);
        var provider = CreateProvider(EmptyMasterData.Directory);

        When("I load it");
        await provider.LoadAsync();

        Then("I expect their date");
        provider.Calendar.Current.Should().Be(GameCalendar.WeeksBack(10));
    }

    private ServerCalendarProvider CreateProvider(string masterDirectory)
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(a => a.GetUtcNow()).Returns(Now);

        return new ServerCalendarProvider(_databaseMock.Object, new MasterDataCache(new MasterDataOptions { Directory = masterDirectory }), clock.Object);
    }
}
