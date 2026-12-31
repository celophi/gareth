using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminGiftsSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly HttpClient _httpClient;

    public AdminGiftsSpecification()
    {
        var masterDataMock = _context.Mock<IMasterDataProvider>();
        masterDataMock.Setup(a => a.InventoryItems).Returns(
        [
            new InventoryItemMasterInfo(1120001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1020001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1100001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1100004, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1080002, 99999, ReleaseWindow.Never),
        ]);
        masterDataMock.Setup(a => a.ObtainableCharacters).Returns(
        [
            new ObtainableMasterInfo(600210102002, "Amanda", 2, ReleaseWindow.Always),
            new ObtainableMasterInfo(600210501001, "Shiloh (Encounter Sprung from a Seed)", 4, ReleaseWindow.Always),
            new ObtainableMasterInfo(600210302001, "Angela (Magic Power in Bloom)", 4, ReleaseWindow.Always),
        ]);
        masterDataMock.Setup(a => a.ObtainableMemoryGems).Returns([new ObtainableMasterInfo(4001010003, null, 2, ReleaseWindow.Always)]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin gifts should list what can be sent by kind, best allies first, and the reasons the game has words for")]
    public async Task Test1()
    {
        When("I list the gifts");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/gifts");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect every kind with names, without the ticket that is not out, and a number for the gem without a name");
        var options = await response.ReadContentAsAsync<TestGiftOptions>();
        options.Gifts.Should().Equal(
            new TestGiftOption { Kind = "SpiritCrystals", ItemId = 0, Name = "Spirit Crystals", Category = "Spirit Crystals", MostAtOnce = 1_000_000 },
            new TestGiftOption { Kind = "Lucre", ItemId = 401010001, Name = "Lucre", Category = "Lucre", MostAtOnce = 10_000_000 },
            new TestGiftOption { Kind = "Item", ItemId = 1020001, Name = "Experience Tome (S)", Category = "Experience Tomes", MostAtOnce = 99999 },
            new TestGiftOption { Kind = "Item", ItemId = 1120001, Name = "Health Serum", Category = "Serums", MostAtOnce = 99999 },
            new TestGiftOption { Kind = "Item", ItemId = 1100004, Name = "Curious Cookie", Category = "Boost items", MostAtOnce = 99999 },
            new TestGiftOption { Kind = "Item", ItemId = 1100001, Name = "Ample Incense", Category = "Boost items", MostAtOnce = 99999 },
            new TestGiftOption { Kind = "Ally", ItemId = 600210302001, Name = "Angela (Magic Power in Bloom)", Category = "4★", MostAtOnce = 10 },
            new TestGiftOption
            {
                Kind = "Ally",
                ItemId = 600210501001,
                Name = "Shiloh (Encounter Sprung from a Seed)",
                Category = "4★",
                MostAtOnce = 10,
            },
            new TestGiftOption { Kind = "Ally", ItemId = 600210102002, Name = "Amanda", Category = "2★", MostAtOnce = 10 },
            new TestGiftOption { Kind = "MemoryGem", ItemId = 4001010003, Name = "Number 4001010003", Category = "2★", MostAtOnce = 10 });
        options.Reasons.Should().Equal(
            new TestGiftReasonOption { MasterReasonId = 430000560000, Text = "Gift from EoM Production Team" },
            new TestGiftReasonOption { MasterReasonId = 430000000002, Text = "Reward" },
            new TestGiftReasonOption { MasterReasonId = 430000900000, Text = "App issue resolution gift" },
            new TestGiftReasonOption { MasterReasonId = 430000900001, Text = "App maintenance completion gift" });
    }
}
