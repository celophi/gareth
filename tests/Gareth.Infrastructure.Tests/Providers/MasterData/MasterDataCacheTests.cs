using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Tests.Providers.MasterData;

public sealed class MasterDataCacheTests
{
    private readonly MasterDataCache _cache = new(new MasterDataOptions { Directory = EmptyMasterData.Directory });

    [Fact(DisplayName = "Master data cache should read the game's data once for a date")]
    public void Test1()
    {
        Given("the data of 235 weeks back, asked for once");
        var first = _cache.For(GameCalendar.WeeksBack(235));

        When("I ask for it again");
        var second = _cache.For(GameCalendar.WeeksBack(235));

        Then("I expect the same data");
        second.Should().BeSameAs(first);
    }

    [Fact(DisplayName = "Master data cache should read the game's data again when the date changes")]
    public void Test2()
    {
        Given("the data of 235 weeks back");
        var before = _cache.For(GameCalendar.WeeksBack(235));

        When("I ask for today's");
        var after = _cache.For(GameCalendar.Today);

        Then("I expect new data");
        after.Should().NotBeSameAs(before);
    }

    [Fact(DisplayName = "Master data cache should refuse when there is no game data")]
    public void Test3()
    {
        Given("a master data folder that does not exist");
        var cache = new MasterDataCache(new MasterDataOptions { Directory = Path.Combine(AppContext.BaseDirectory, "no-game-files", "no-master-data") });

        When("I ask for today's data");
        var read = () => cache.For(GameCalendar.Today);

        Then("I expect it refused, saying what to do");
        read.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain("There is no master data in");
    }
}
