using Gareth.Infrastructure.Providers.Database;
using MongoDB.Bson;
using MongoDB.Driver;

using static Gareth.Infrastructure.Tests.Common.TestNotices;

namespace Gareth.Infrastructure.Tests.Providers.Database;

public sealed partial class MongoGameDatabaseProviderTests
{
    private static readonly DateTime NoticeStart = new(2026, 12, 26, 16, 0, 0, DateTimeKind.Utc);

    [Theory(DisplayName = "Mongo game database provider should list the notices active at a time, latest start first, ")]
    [InlineData("from the moment one starts", -1, "bounded")]
    [InlineData("with every one that has started", 0, "open,bounded")]
    [InlineData("without one that ends at that moment", 1, "open")]
    [InlineData("with none before the first start", -2, "")]
    public async Task Test56(string _, int minutesFromStart, string expectedIds)
    {
        Given("a notice without an end, and one that starts a minute earlier and ends a minute later");
        await _database.InsertNoticeAsync(Notice() with { Id = "bounded", StartsAtUtc = NoticeStart.AddMinutes(-1), EndsAtUtc = NoticeStart.AddMinutes(1) }, TestContext.Current.CancellationToken);
        await _database.InsertNoticeAsync(Notice() with { Id = "open", StartsAtUtc = NoticeStart }, TestContext.Current.CancellationToken);

        When("I list the notices active at that time");
        var active = await _database.ListActiveNoticesAsync(NoticeStart.AddMinutes(minutesFromStart), TestContext.Current.CancellationToken);

        Then("I expect a start to count and an end not to");
        string.Join(',', active.Select(notice => notice.Id)).Should().Be(expectedIds);
    }

    [Fact(DisplayName = "Mongo game database provider should list every notice as it was stored, latest start first")]
    public async Task Test57()
    {
        Given("two notices stored out of order");
        var earlier = Notice() with { Id = "earlier", StartsAtUtc = NoticeStart, EndsAtUtc = NoticeStart.AddDays(1) };
        var later = Notice() with { Id = "later", StartsAtUtc = NoticeStart.AddMinutes(1) };
        await _database.InsertNoticeAsync(earlier, TestContext.Current.CancellationToken);
        await _database.InsertNoticeAsync(later, TestContext.Current.CancellationToken);

        When("I list them");
        var notices = await _database.ListNoticesAsync(TestContext.Current.CancellationToken);

        Then("I expect both unchanged, the later start first");
        notices.Should().Equal(later, earlier);
    }

    [Fact(DisplayName = "Mongo game database provider should replace a stored notice, and nothing when the notice is unknown")]
    public async Task Test58()
    {
        Given("a stored notice, and a change to one that isn't stored");
        await _database.InsertNoticeAsync(Notice(), TestContext.Current.CancellationToken);
        var isUnknownReplaced = await _database.ReplaceNoticeAsync(Notice() with { Id = "unknown" }, TestContext.Current.CancellationToken);

        When("I replace the stored one");
        var isReplaced = await _database.ReplaceNoticeAsync(Notice() with { Title = "After" }, TestContext.Current.CancellationToken);

        Then("I expect only that one changed, and no second notice");
        isReplaced.Should().BeTrue();
        isUnknownReplaced.Should().BeFalse();
        (await _database.GetNoticeAsync(NoticeId, TestContext.Current.CancellationToken)).Should().Be(Notice() with { Title = "After" });
        (await _database.GetNoticeAsync("unknown", TestContext.Current.CancellationToken)).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should read a notice's image only through its own notice")]
    public async Task Test59()
    {
        Given("an image of one notice");
        await _database.InsertNoticeImageAsync(Image(), TestContext.Current.CancellationToken);

        When("I read it through its notice");
        var image = await _database.GetNoticeImageAsync(NoticeId, ImageId, TestContext.Current.CancellationToken);

        Then("I expect it as it was stored, and nothing through another notice");
        image.Should().BeEquivalentTo(Image());
        (await _database.ListNoticeImageIdsAsync(NoticeId, TestContext.Current.CancellationToken)).Should().Equal(ImageId);
        (await _database.GetNoticeImageAsync("other", ImageId, TestContext.Current.CancellationToken)).Should().BeNull();
        (await _database.ListNoticeImageIdsAsync("other", TestContext.Current.CancellationToken)).Should().BeEmpty();
    }

    [Fact(DisplayName = "Mongo game database provider should delete a notice with its images, and leave other notices alone")]
    public async Task Test60()
    {
        Given("two notices with an image each");
        await _database.InsertNoticeAsync(Notice(), TestContext.Current.CancellationToken);
        await _database.InsertNoticeImageAsync(Image(), TestContext.Current.CancellationToken);
        await _database.InsertNoticeAsync(Notice() with { Id = "other" }, TestContext.Current.CancellationToken);
        await _database.InsertNoticeImageAsync(Image() with { Id = "other-image", NoticeId = "other" }, TestContext.Current.CancellationToken);

        When("I delete the first");
        var isDeleted = await _database.DeleteNoticeAsync(NoticeId, TestContext.Current.CancellationToken);

        Then("I expect it gone with its image, and the other still there");
        isDeleted.Should().BeTrue();
        (await _database.DeleteNoticeAsync(NoticeId, TestContext.Current.CancellationToken)).Should().BeFalse();
        (await _database.ListNoticesAsync(TestContext.Current.CancellationToken)).Should().ContainSingle().Which.Id.Should().Be("other");
        (await _database.ListNoticeImageIdsAsync(NoticeId, TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await _database.ListNoticeImageIdsAsync("other", TestContext.Current.CancellationToken)).Should().Equal("other-image");
    }

    [Theory(DisplayName = "Mongo game database provider should create an index at startup for ")]
    [InlineData("the start of notices", MongoGameDatabaseProvider.NoticesCollectionName, MongoGameDatabaseProvider.NoticeStartIndexName)]
    [InlineData("the notice of an image", MongoGameDatabaseProvider.NoticeImagesCollectionName, MongoGameDatabaseProvider.NoticeImageNoticeIndexName)]
    public async Task Test61(string _, string collectionName, string indexName)
    {
        Given("a database the provider has set up");
        using var client = new MongoClient(_connectionString);
        var collection = client.GetDatabase(MongoUrl.Create(_connectionString).DatabaseName).GetCollection<BsonDocument>(collectionName);

        When("I list the collection's indexes");
        var indexes = await (await collection.Indexes.ListAsync(TestContext.Current.CancellationToken)).ToListAsync(TestContext.Current.CancellationToken);

        Then("I expect that index");
        indexes.Select(index => index["name"].AsString).Should().Contain(indexName);
    }

    [Fact(DisplayName = "Mongo game database provider should delete only the named images of a notice")]
    public async Task Test62()
    {
        Given("a notice with two images, and another notice's image");
        await _database.InsertNoticeImageAsync(Image(), TestContext.Current.CancellationToken);
        await _database.InsertNoticeImageAsync(Image() with { Id = UnusedImageId }, TestContext.Current.CancellationToken);
        await _database.InsertNoticeImageAsync(Image() with { Id = "other-image", NoticeId = "other" }, TestContext.Current.CancellationToken);

        When("I delete one of the first notice's images, naming the other notice's image too");
        await _database.DeleteNoticeImagesAsync(NoticeId, [UnusedImageId, "other-image"], TestContext.Current.CancellationToken);

        Then("I expect only that one gone");
        (await _database.ListNoticeImageIdsAsync(NoticeId, TestContext.Current.CancellationToken)).Should().Equal(ImageId);
        (await _database.ListNoticeImageIdsAsync("other", TestContext.Current.CancellationToken)).Should().Equal("other-image");
    }
}
