using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public sealed class AccountTransferTests : BunitContext
{
    private const long DestinationUserId = 1000001;
    private const string TrevorExport = """
        {"formatVersion":1,"sourceUserId":1000002,"playerName":"Trevor","player":{"name":"Trevor","gems":40},"sha256":"6b8661af1a9bb0d67dd51b3ad3cb2ab3e88b59a232af0593c648d4dc85b2fcae"}
        """;

    private static readonly AccountBalanceSummary Destination = new(DestinationUserId, "New account", 0, 0)
    {
        PlayerVersion = 7,
    };

    [Fact(DisplayName = "Account transfer should preview the source and destination before importing a player")]
    public void Test1()
    {
        Given("the destination account already belongs to a device");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));

        When("I choose Trevor's export on the destination account");
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(TrevorExport, "trevor.json"));

        Then("I expect to see both identities and an import button that needs an explicit destination ID");
        screen.Link("Download player export").Address.Should().Be("/accounts/1000001/export");
        screen.Facts.Should().Equal(("Source player", "Trevor · User ID 1000002"), ("Destination account", "New account · User ID 1000001"));
        screen.Text.Should().Contain("replace the destination's current game progress");
        screen.EnabledButtons.Should().NotContain("Import player data");
    }

    [Fact(DisplayName = "Account transfer should require confirmation and send a guarded import")]
    public void Test2()
    {
        Given("Trevor's export is previewed on a new destination account");
        AccountPlayerImportRequest? sent = null;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            ImportPlayer = (_, request) =>
            {
                sent = request;
                return Task.FromResult(new AccountPlayerImportSummary(DestinationUserId, "Trevor"));
            },
        });
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(TrevorExport, "trevor.json"));
        screen.Type("Type destination User ID 1000001 to confirm", "1000001");

        When("I approve the import");
        screen.Press("Import player data");

        Then("I expect the package to be posted with the target's current version as a guard");
        sent.Should().NotBeNull();
        sent!.ExpectedTargetVersion.Should().Be(7);
        sent.Package!.SourceUserId.Should().Be(1000002);
        screen.Status.Should().Contain("Imported Trevor into User ID 1000001");
    }

    [Fact(DisplayName = "Account transfer should refuse a file that is not a player export")]
    public void Test3()
    {
        Given("the destination account is shown");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));

        When("I choose unrelated JSON");
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText("{}", "other.json"));

        Then("I expect an error and no import confirmation form");
        screen.Alert.Should().Contain("Could not read this file as a Gareth player export");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Account transfer should clear confirmation after a stale target conflict")]
    public void Test4()
    {
        Given("the destination account changes before import is saved");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            ImportPlayer = (_, _) => throw new HttpRequestException("Changed", null, HttpStatusCode.Conflict),
        });
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(TrevorExport, "trevor.json"));
        screen.Type("Type destination User ID 1000001 to confirm", "1000001");

        When("I try to import from the stale page");
        screen.Press("Import player data");

        Then("I expect to review and confirm again");
        screen.Alert.Should().Contain("changed since this page loaded");
        screen.EnabledButtons.Should().NotContain("Import player data");
    }

    [Fact(DisplayName = "Account transfer should reject an export larger than the upload limit")]
    public void Test5()
    {
        Given("the destination account is shown");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));
        var oversized = InputFileContent.CreateFromBinary(new byte[PlayerTransferPackage.MaxFileBytes + 1], "large.json");

        When("I choose a file beyond the upload limit");
        screen.Attach("Gareth player export (.json)", oversized);

        Then("I expect a size error without an import form");
        screen.Alert.Should().Contain("larger than the 21 MB upload limit");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Account transfer should reject malformed JSON before offering import")]
    public void Test6()
    {
        Given("the destination account is shown");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));

        When("I choose a malformed export file");
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText("not json", "broken.json"));

        Then("I expect a read error without an import form");
        screen.Alert.Should().Contain("Could not read this file");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Account transfer should show unnamed players without inventing a name")]
    public void Test7()
    {
        Given("the source and destination have no player names");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            ImportPlayer = (_, _) => Task.FromResult(new AccountPlayerImportSummary(DestinationUserId, null)),
        });
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination with { Name = null }));
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(
            """{"formatVersion":1,"sourceUserId":1000002,"playerName":null,"player":{"name":""},"sha256":"1390696a77e5d6f4375e9b36450c26bb67e99662fcd31b71cecd8ceda332040e"}""", "unnamed.json"));
        screen.Type("Type destination User ID 1000001 to confirm", "1000001");

        When("I import the unnamed player");
        screen.Press("Import player data");

        Then("I expect the import result to identify the account without inventing a name");
        screen.Status.Should().Contain("Imported (not named yet) into User ID 1000001");
    }

    [Theory(DisplayName = "Account transfer should explain an import failure when ")]
    [InlineData("the package is rejected", HttpStatusCode.BadRequest, "Invalid transfer", "Invalid transfer")]
    [InlineData("the server is unavailable", HttpStatusCode.ServiceUnavailable, "Unavailable", "Could not import the player data")]
    public void Test8(string _, HttpStatusCode status, string reason, string shown)
    {
        Given("a valid export and a confirmed destination");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            ImportPlayer = (_, _) => throw new HttpRequestException(reason, null, status),
        });
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(TrevorExport, "trevor.json"));
        screen.Type("Type destination User ID 1000001 to confirm", "1000001");

        When("I try to import the file");
        screen.Press("Import player data");

        Then("I expect a useful error without a success message");
        screen.Alert.Should().Contain(shown);
        screen.Status.Should().BeNull();
    }

    [Theory(DisplayName = "Account transfer should reject an invalid player export when it has ")]
    [InlineData("no package", "null")]
    [InlineData("an invalid source ID", """{"formatVersion":1,"sourceUserId":0,"playerName":"Trevor","player":{"name":"Trevor"},"sha256":"hash"}""")]
    [InlineData("no player object", """{"formatVersion":1,"sourceUserId":1000002,"playerName":"Trevor","player":[],"sha256":"hash"}""")]
    public void Test9(string _, string contents)
    {
        Given("the destination account is shown");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());
        var screen = this.Show<AccountTransfer>(parameters => parameters.Add(page => page.Account, Destination));

        When("I choose an export without a valid player package");
        screen.Attach("Gareth player export (.json)", InputFileContent.CreateFromText(contents, "invalid.json"));

        Then("I expect a format error and no import confirmation form");
        screen.Alert.Should().Contain("Choose a Gareth player export");
        screen.Buttons.Should().BeEmpty();
    }
}
