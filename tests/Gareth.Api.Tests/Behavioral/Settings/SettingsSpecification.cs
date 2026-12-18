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
        using var context = ContextWith("Game:CatalogHash", "");

        When("the server starts");
        var start = () => context.CreateClient();

        Then("I expect it to start");
        start.Should().NotThrow();
    }

    private static BehavioralTestContext<Program> ContextWith(string setting, string value)
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments[setting] = value;
        return new BehavioralTestContext<Program>(arguments);
    }
}
