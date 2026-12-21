using Gareth.Api.Cdn;
using Gareth.Api.Ggl;
using Gareth.Api.Maintenance;
using Gareth.Api.Protocol;
using Gareth.Api.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.MasterData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Tests.Behavioral.Settings;

public sealed class SettingsSpecification
{
    [Theory(DisplayName = "Server should refuse to start and name the setting when ")]
    [InlineData("the connection string is empty", "ConnectionStrings:Gareth", "")]
    [InlineData("the signing key path is empty", "Signing:PrivateKeyPath", "")]
    [InlineData("the master data folder is empty", "MasterData:Directory", "")]
    [InlineData("the asset bundle folder is empty", "Cdn:Directory", "")]
    [InlineData("the asset pack folder is empty", "Cdn:ApkPackDirectory", "")]
    [InlineData("the server hash is empty", "Game:ServerHash", "")]
    [InlineData("the catalog hash is not a hash", "Game:CatalogHash", "not-a-catalog-hash")]
    [InlineData("the app id is empty", "Ggl:AppId", "")]
    [InlineData("the calendar shift is negative", "Calendar:ShiftWeeks", "-1")]
    [InlineData("the calendar shift is over a hundred years", "Calendar:ShiftWeeks", "5201")]
    public void Test1(string _, string setting, string value)
    {
        Given("the setting has a value it can't use");
        using var context = ContextWith(setting, value);

        When("the server starts");
        var start = () => context.CreateClient();

        Then("I expect it to stop with a message that names the setting");
        start.Should().Throw<OptionsValidationException>().WithMessage($"*{setting}*");
    }

    [Fact(DisplayName = "Server should refuse to start and name the setting when a number setting is not a number")]
    public void Test2()
    {
        Given("the setting Maintenance:Enabled is 'yes'");
        using var context = ContextWith("Maintenance:Enabled", "yes");

        When("the server starts");
        var start = () => context.CreateClient();

        Then("I expect it to stop with a message that names the setting");
        start.Should().Throw<InvalidOperationException>().WithMessage("*Maintenance:Enabled*");
    }

    [Fact(DisplayName = "Server should start when the catalog hash is empty")]
    public void Test3()
    {
        Given("the setting Game:CatalogHash is empty");
        using var context = ContextWith("Game:CatalogHash", string.Empty);

        When("the server starts");
        var start = () => context.CreateClient();

        Then("I expect it to start");
        start.Should().NotThrow();
    }

    [Fact(DisplayName = "Server should take every default from appsettings.json")]
    public void Test4()
    {
        Given("a server in production, with only the signing key path set");
        using var context = new BehavioralTestContext<Program>(new Dictionary<string, object>
        {
            ["environment"] = "Production",
            ["Signing:PrivateKeyPath"] = "behavioral-tests-use-a-mock.pem",
        });

        When("the server starts");
        var services = context.Server.Services;

        Then("I expect the defaults that appsettings.json holds");
        services.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString
            .Should().Be("mongodb://localhost:27017/gareth");
        services.GetRequiredService<IOptions<MasterDataOptions>>().Value.Directory.Should().Be("data/server/master");
        services.GetRequiredService<IOptions<CdnOptions>>().Value.Should().Be(new CdnOptions
        {
            Directory = "data/server/cdn",
            ApkPackDirectory = "data/server/assetpacks",
        });
        services.GetRequiredService<IOptions<GameProtocolOptions>>().Value.Should().Be(new GameProtocolOptions
        {
            ServerHash = "gareth",
            CatalogHash = string.Empty,
        });
        services.GetRequiredService<IOptions<GglOptions>>().Value.Should().Be(new GglOptions
        {
            AppId = "701804407732287",
            PlaceholderKeyword = "\u2063eom-local-placeholder\u2063",
        });
        services.GetRequiredService<IOptions<MaintenanceOptions>>().Value.Should().Be(new MaintenanceOptions
        {
            Enabled = 0,
            Start = 0,
            End = 0,
            Region = "ALL",
        });
        services.GetRequiredService<IOptions<GameplayOptions>>().Value.Should().Be(new GameplayOptions
        {
            ChargeStamina = true,
        });
        services.GetRequiredService<GameCalendar>().Should().Be(GameCalendar.Today);
    }

    [Fact(DisplayName = "Server should read Gameplay:ChargeStamina when an operator turns stamina off")]
    public void Test5()
    {
        Given("the setting Gameplay:ChargeStamina is false");
        using var context = ContextWith("Gameplay:ChargeStamina", "false");

        When("the server starts");
        var options = context.Server.Services.GetRequiredService<IOptions<GameplayOptions>>().Value;

        Then("I expect stamina charging to be off");
        options.ChargeStamina.Should().BeFalse();
    }

    [Fact(DisplayName = "Server should shift the game's calendar back by Calendar:ShiftWeeks")]
    public void Test6()
    {
        Given("the setting Calendar:ShiftWeeks is 236");
        using var context = ContextWith("Calendar:ShiftWeeks", "236");

        When("the server starts");
        var calendar = context.Server.Services.GetRequiredService<GameCalendar>();

        Then("I expect the calendar 236 weeks back");
        calendar.Shift.Should().Be(TimeSpan.FromDays(7 * 236));
        calendar.ShownAt(new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero)).Should().Be(new DateTimeOffset(2022, 6, 12, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact(DisplayName = "Server should refuse to start without master data, and say to run start")]
    public void Test7()
    {
        Given("a server whose master data folder does not exist, with its master data loader kept");
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["MasterData:Directory"] = Path.Combine(AppContext.BaseDirectory, "no-game-files", "no-master-data");
        using var factory = new ConfigurableWebApplicationFactory<Program>(new ConfigurableWebApplicationFactoryOptions
        {
            CommandLineArguments = () => arguments,
            HostedServiceFilter = descriptor => descriptor.ImplementationType?.Name != "MasterDataLoader",
        });

        When("the server starts");
        var start = () => factory.Server;

        Then("I expect it to stop with what to do");
        start.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("There is no master data in").And.Contain("Run ./gareth start");
    }

    private static BehavioralTestContext<Program> ContextWith(string setting, string value)
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments[setting] = value;
        return new BehavioralTestContext<Program>(arguments);
    }
}
