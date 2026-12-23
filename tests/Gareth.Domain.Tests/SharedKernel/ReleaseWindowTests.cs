using System.Globalization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.SharedKernel;

public class ReleaseWindowTests
{
    private static readonly DateTime OpenAt = new(2022, 7, 15, 4, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime CloseAt = new(2022, 9, 30, 3, 59, 59, DateTimeKind.Unspecified);

    [Theory(DisplayName = "Release window should be open ")]
    [InlineData("at its UTC opening time", false, "us", "2022-07-15T04:00:00Z", true)]
    [InlineData("not one second before its UTC opening time", false, "us", "2022-07-15T03:59:59Z", false)]
    [InlineData("at its UTC closing time", false, "us", "2022-09-30T03:59:59Z", true)]
    [InlineData("not one second after its UTC closing time", false, "us", "2022-09-30T04:00:00Z", false)]
    [InlineData("at its local opening time in Asia Pacific, 19:00 UTC the day before", true, "ap", "2022-07-14T19:00:00Z", true)]
    [InlineData("not before its local opening time in Asia Pacific", true, "ap", "2022-07-14T18:59:59Z", false)]
    [InlineData("at its local opening time in the Americas, 12:00 UTC", true, "us", "2022-07-15T12:00:00Z", true)]
    [InlineData("not before its local opening time in the Americas", true, "us", "2022-07-15T11:59:59Z", false)]
    public void Test1(string _, bool isLocal, string regionCode, string now, bool expected)
    {
        Given("a release window from 2022/07/15 4:00:00 to 2022/09/30 3:59:59");
        var window = new ReleaseWindow(OpenAt, CloseAt, isLocal);

        When("I ask whether it is open");
        var isOpen = window.IsOpenAt(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), GameRegion.FromCode(regionCode)!);

        Then("I expect the answer");
        isOpen.Should().Be(expected);
    }

    [Fact(DisplayName = "Release window should be open long ago when it has no times")]
    public void Test2()
    {
        When("I ask whether the always-open window is open long ago");
        var past = ReleaseWindow.Always.IsOpenAt(DateTimeOffset.UnixEpoch, GameRegion.Americas);

        Then("I expect it open");
        past.Should().BeTrue();
    }

    [Fact(DisplayName = "Release window should be open far ahead when it has no times")]
    public void Test3()
    {
        When("I ask whether the always-open window is open far ahead");
        var future = ReleaseWindow.Always.IsOpenAt(DateTimeOffset.MaxValue, GameRegion.Americas);

        Then("I expect it open");
        future.Should().BeTrue();
    }

    [Fact(DisplayName = "Release window should never be open when its release is missing")]
    public void Test4()
    {
        When("I ask whether the never-open window is open now");
        var isOpen = ReleaseWindow.Never.IsOpenAt(Defaults.UtcNow, GameRegion.AsiaPacific);

        Then("I expect it closed");
        isOpen.Should().BeFalse();
    }

    [Theory(DisplayName = "Game region should be found by its code, for ")]
    [InlineData("us", "us")]
    [InlineData("eu", "eu")]
    [InlineData("ap", "ap")]
    [InlineData("jp", null)]
    [InlineData(null, null)]
    public void Test5(string? code, string? expected)
    {
        When("I look up the region");
        var region = GameRegion.FromCode(code);

        Then("I expect the region with that code, or none");
        region?.Code.Should().Be(expected);
        (region is null).Should().Be(expected is null);
    }
}
