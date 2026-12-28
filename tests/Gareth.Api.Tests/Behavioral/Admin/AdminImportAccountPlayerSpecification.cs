using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminImportAccountPlayerSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private readonly AccountDataModel _sourceAccount = new() { Number = 6, Uuid = "source-uuid", DevicePublicKey = "source-key" };
    private AccountDataModel? _targetAccount = new() { Number = 2, Uuid = "target-uuid", DevicePublicKey = "target-key" };
    private readonly PlayerDataModel _source = new()
    {
        Number = 6,
        Name = "Trevor",
        Version = 7,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 120,
        Items = [new BalanceDataModel { MasterId = 1020001, Quantity = 40 }],
        Characters = [new CharacterDataModel { CharacterId = "trevor-character", MasterCharacterId = 4000101, Level = 70 }],
        QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = 10001, ClearCount = 1 }],
        InvitedBy = 3,
        HelperUses = [new HelperUseDataModel { Friend = 4, Count = 1 }],
        QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = 10002, CoopRoomId = "old-room" },
        Rankings = [new RankingDataModel { MasterEventId = 123, ReportedUserIds = [1000004] }],
    };
    private PlayerDataModel _target = new() { Number = 2, Name = "Fresh", Version = 3, RegisteredAt = Defaults.RegisteredAtUnixSeconds };

    public AdminImportAccountPlayerSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetAccountByNumberAsync(6)).ReturnsAsync(() => _sourceAccount);
        _databaseMock.Setup(database => database.GetAccountByNumberAsync(2)).ReturnsAsync(() => _targetAccount);
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(6)).ReturnsAsync(() => _source);
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(2)).ReturnsAsync(() => _target);
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _target = saved with { Version = saved.Version + 1 };
                return Task.FromResult(DocumentSave.Saved);
            });
        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin import account player should move progress onto an existing device identity without source relationships")]
    public async Task Test1()
    {
        Given("Trevor's exported progress and a fresh account on the destination server");
        var package = await ExportAsync();

        When("I import the package onto the destination account");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect his save at the destination number and the device identity unchanged");
        await response.ShouldBeOkWithResponseAsync(new TestAccountPlayerImportSummary { UserId = 1000002, Name = "Trevor" });
        _target.Number.Should().Be(2);
        _target.Version.Should().Be(4);
        _target.Name.Should().Be("Trevor");
        _target.Gems.Should().Be(120);
        _target.Items.Single().Quantity.Should().Be(40);
        _target.Characters.Single().Level.Should().Be(70);
        _target.QuestChapters.Single().ClearCount.Should().Be(1);
        _target.InvitedBy.Should().Be(0);
        _target.HelperUses.Should().BeEmpty();
        _target.QuestBattle.Should().BeNull();
        _target.Rankings.Single().ReportedUserIds.Should().BeEmpty();
        _source.Number.Should().Be(6);
        _targetAccount!.Uuid.Should().Be("target-uuid");
        _targetAccount.DevicePublicKey.Should().Be("target-key");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.Is<PlayerDataModel>(saved => saved.Version == 3)), Times.Once());
        _databaseMock.Verify(database => database.ReplaceAccountAsync(It.IsAny<AccountDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account player should reject a changed destination save")]
    public async Task Test2()
    {
        Given("the dashboard saw destination version 2 before the player continued");
        var package = await ExportAsync();

        When("I import with that stale version");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 2 });

        Then("I expect a conflict and no replacement");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _target.Name.Should().Be("Fresh");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account player should reject a destination save that changes during the import")]
    public async Task Test3()
    {
        Given("the player saves at the same moment as the import");
        var package = await ExportAsync();
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns(() =>
            {
                _target = _target with { Version = 4 };
                return Task.FromResult(DocumentSave.Conflict);
            });

        When("I import the exported progress");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect a conflict after one try, without replacing the player");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _target.Name.Should().Be("Fresh");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin import account player should reject an altered transfer file before saving")]
    public async Task Test4()
    {
        Given("the export's checksum has been altered");
        var package = (await ExportAsync()) with { Sha256 = "bad-checksum" };

        When("I submit that file");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect a bad request and no replacement");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountTransferInvalid",
            "This player transfer file is invalid or incompatible with this version of Gareth.",
            "The transfer file's player checksum does not match its contents.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account player should reject an incompatible transfer format")]
    public async Task Test5()
    {
        Given("the file names a future transfer format");
        var package = (await ExportAsync()) with { FormatVersion = 2 };

        When("I submit the unsupported file");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect a bad request and no replacement");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountTransferInvalid",
            "This player transfer file is invalid or incompatible with this version of Gareth.",
            "Expected a Gareth player transfer file with format version 1.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account player should return not found when the destination device account is missing")]
    public async Task Test6()
    {
        Given("the target account was removed before import");
        var package = await ExportAsync();
        _targetAccount = null;

        When("I import onto that user id");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect not found without replacing a player");
        response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin import account player should require the admin key before reading either account")]
    public async Task Test7()
    {
        Given("a valid player transfer package");
        var package = await ExportAsync();
        _databaseMock.Invocations.Clear();

        When("I import without an admin key");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 }, key: null);

        Then("I expect unauthorized and no database reads or writes");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _databaseMock.Verify(database => database.GetAccountByNumberAsync(It.IsAny<long>()), Times.Never());
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin import account player should reject a file with a matching checksum but with ")]
    [InlineData("the same item twice", "items", """[{"masterId":1020001,"quantity":1},{"masterId":1020001,"quantity":2}]""", "The player save is damaged and can't be read.")]
    [InlineData("an empty item", "items", "[null]", "This version of Gareth can't read the player save's field items.")]
    [InlineData("an empty character", "characters", "[null]", "This version of Gareth can't read the player save's field characters.")]
    [InlineData("no items at all", "items", "null", "This version of Gareth can't read the player save's field items.")]
    [InlineData("crystals below zero", "gems", "-500", "The player save has an amount below zero or above the game's limit.")]
    [InlineData("more of an item than the game allows", "items", """[{"masterId":1020001,"quantity":2000000000}]""", "The player save has an amount below zero or above the game's limit.")]
    [InlineData("a character twice", "characters", """[{"characterId":"c00000003","level":1},{"characterId":"c00000003","level":2}]""", "The player save has the same character id twice.")]
    [InlineData("a date that doesn't exist", "registeredAt", "900000000000000000", "The player save is damaged and can't be read.")]
    [InlineData("no registration date", "registeredAt", "0", "The player save has no registration date.")]
    [InlineData("a field this Gareth doesn't know", "wings", "2", "This version of Gareth can't read the player save's field wings.")]
    [InlineData("another player's name", "name", "\"Someone else\"", "The transfer file's player identity does not match its header.")]
    public async Task Test8(string _, string field, string value, string details)
    {
        Given("an export edited that way, with its checksum worked out again");
        var package = WithPlayerField(await ExportAsync(), field, value);

        When("I submit that file");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect a bad request and the destination player as it was");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountTransferInvalid",
            "This player transfer file is invalid or incompatible with this version of Gareth.",
            details);
        _target.Name.Should().Be("Fresh");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin import account player should reject a request ")]
    [InlineData("without a file", null)]
    [InlineData("whose source player can't exist", 5L)]
    public async Task Test9(string _, long? sourceUserId)
    {
        Given("a request with an unusable file");
        var package = sourceUserId is { } id ? (await ExportAsync()) with { SourceUserId = id } : null;

        When("I submit it");
        var response = await ImportAsync(new TestAccountPlayerImportRequest { Package = package, ExpectedTargetVersion = 3 });

        Then("I expect a bad request and no replacement");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountTransferInvalid",
            "This player transfer file is invalid or incompatible with this version of Gareth.",
            "Expected a Gareth player transfer file with format version 1.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    private static TestPlayerTransferPackage WithPlayerField(TestPlayerTransferPackage package, string field, string value)
    {
        var save = JsonNode.Parse(package.Player.GetRawText())!.AsObject();
        save[field] = JsonNode.Parse(value);
        var player = JsonSerializer.SerializeToElement(save);

        return package with { Player = player, Sha256 = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(player))) };
    }

    private async Task<TestPlayerTransferPackage> ExportAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/accounts/1000006/export");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        return (await response.ReadContentAsAsync<TestPlayerTransferPackage>())!;
    }

    private async Task<HttpResponseMessage> ImportAsync(TestAccountPlayerImportRequest change, string? key = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/accounts/1000002/import")
        {
            Content = JsonContent.Create(change),
        };
        if (key is not null)
        {
            request.Headers.Add(AdminHeaders.ApiKey, key);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
