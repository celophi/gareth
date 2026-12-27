using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public sealed class NoticesTests : BunitContext
{
    private static readonly NoticeRecord Live = new(
        "notice-1", "Welcome", "<p>Welcome back.</p>",
        new DateTimeOffset(2022, 1, 1, 0, 0, 0, TimeSpan.Zero), null);

    public NoticesTests() => Services.AddSingleton(TimeProvider.System);

    [Fact(DisplayName = "Notices page should list notices and render their titles as text")]
    public void Test1()
    {
        Given("the server has a live notice with markup in its title");
        var notice = Live with { Title = "<script>Welcome</script>" };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([notice]),
        });

        When("I open the notices page");
        var screen = this.Show<Notices>();

        Then("I expect the notice listed, without the title becoming executable markup");
        screen.Row("<script>Welcome</script>").Text.Should().Contain("Live");
    }

    [Fact(DisplayName = "Notices page should create a notice with explicit UTC start and end times")]
    public void Test2()
    {
        Given("the server has no notices");
        var notices = new List<NoticeRecord>();
        NoticeChange? submitted = null;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>(notices),
            CreateNotice = change =>
            {
                submitted = change;
                var saved = new NoticeRecord("notice-2", change.Title, change.Html, change.StartsAt, change.EndsAt);
                notices.Add(saved);
                return Task.FromResult(saved);
            },
        });
        var screen = this.Show<Notices>();

        Given("a title, HTML, and UTC time window");
        screen.Type("Title", "  Maintenance  ");
        screen.Type("Content (HTML)", "<p>Tomorrow</p>");
        screen.Type("Start (UTC)", "2026-12-26T16:05:00");
        screen.Type("End (UTC, optional)", "2026-12-31T16:00:00");

        When("I save the notice");
        screen.Press("Add notice");

        Then("I expect an exact UTC schedule and a visible confirmation");
        submitted.Should().Be(new NoticeChange(
            "Maintenance", "<p>Tomorrow</p>",
            new DateTimeOffset(2026, 12, 26, 16, 5, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 16, 0, 0, TimeSpan.Zero)));
        screen.Status.Should().Be("Notice added.");
        screen.Table.Rows.Should().ContainSingle(row => row[0] == "Maintenance");
    }

    [Fact(DisplayName = "Notices page should reject an end before the start without calling the API")]
    public void Test3()
    {
        Given("the server has no notices");
        var called = false;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([]),
            CreateNotice = _ =>
            {
                called = true;
                return Task.FromResult(Live);
            },
        });
        var screen = this.Show<Notices>();
        screen.Type("Title", "Notice");
        screen.Type("Content (HTML)", "<p>Body</p>");
        screen.Type("Start (UTC)", "2026-12-28T14:00:00");
        screen.Type("End (UTC, optional)", "2026-12-27T13:30:00");

        When("I save the notice");
        screen.Press("Add notice");

        Then("I expect validation to stop it");
        called.Should().BeFalse();
        screen.Alert.Should().Contain("later than the start");
    }

    [Fact(DisplayName = "Notices page should edit a saved notice")]
    public void Test4()
    {
        Given("the server has a notice");
        var notices = new List<NoticeRecord> { Live };
        NoticeChange? updated = null;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>(notices),
            UpdateNotice = (id, change) =>
            {
                id.Should().Be(Live.Id);
                updated = change;
                var saved = new NoticeRecord(id, change.Title, change.Html, change.StartsAt, change.EndsAt);
                notices[0] = saved;
                return Task.FromResult(saved);
            },
        });
        var screen = this.Show<Notices>();

        Given("I edit the notice title");
        screen.Row("Welcome").Press("Edit");
        screen.Type("Title", "Updated welcome");

        When("I save the change");
        screen.Press("Save changes");

        Then("I expect the edit saved");
        updated!.Title.Should().Be("Updated welcome");
        screen.Status.Should().Be("Notice updated.");
    }

    [Fact(DisplayName = "Notices page should delete a notice only after confirmation")]
    public void Test5()
    {
        Given("the server has a notice");
        var notices = new List<NoticeRecord> { Live };
        string? deleted = null;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>(notices),
            DeleteNotice = id =>
            {
                deleted = id;
                notices.Clear();
                return Task.CompletedTask;
            },
        });
        var screen = this.Show<Notices>();

        Given("I ask to delete the notice");
        screen.Row("Welcome").Press("Delete");
        deleted.Should().BeNull();
        screen.Table.Rows.Should().ContainSingle(row => row[0] == "Welcome");

        When("I confirm deletion");
        screen.Row("Welcome").Press("Confirm delete");

        Then("I expect only that notice removed");
        deleted.Should().Be(Live.Id);
        screen.Table.Rows.Should().BeEmpty();
    }

    [Fact(DisplayName = "Notices page should show when it cannot load the saved notices")]
    public void Test6()
    {
        Given("the admin API is unavailable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => throw new HttpRequestException("Unavailable"),
        });

        When("I open the notices page");
        var screen = this.Show<Notices>();

        Then("I expect an error instead of an empty list that suggests no notices exist");
        screen.Alert.Should().Contain("Could not load notices");
        screen.Buttons.Should().BeEmpty();
    }

    [Fact(DisplayName = "Notices page should distinguish scheduled and ended notices from live ones")]
    public void Test7()
    {
        Given("the server has notices with different time windows");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([
                Live,
                Live with { Id = "future", Title = "Future", StartsAt = new DateTimeOffset(2099, 1, 1, 0, 0, 0, TimeSpan.Zero) },
                Live with { Id = "ended", Title = "Ended", EndsAt = new DateTimeOffset(2023, 1, 1, 0, 0, 0, TimeSpan.Zero) },
            ]),
        });

        When("I open the notices page");
        var screen = this.Show<Notices>();

        Then("I expect the time windows to be clear before I edit them");
        screen.Table.Rows.Select(row => (Title: row[0], Now: row[3]))
            .Should().Equal(("Welcome", "Live"), ("Future", "Scheduled"), ("Ended", "Ended"));
    }

    [Theory(DisplayName = "Notices page should report an invalid UTC field without sending a notice: ")]
    [InlineData("invalid start", "bad start", "", "valid UTC start")]
    [InlineData("invalid end", "2026-12-26T16:05", "bad end", "valid UTC end")]
    public void Test8(string _, string start, string end, string expectedError)
    {
        Given("a notice with an invalid UTC field");
        var called = false;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([]),
            CreateNotice = _ => { called = true; return Task.FromResult(Live); },
        });
        var screen = this.Show<Notices>();
        screen.Type("Title", "Dates");
        screen.Type("Content (HTML)", "<p>Dates</p>");
        screen.Type("Start (UTC)", start);
        screen.Type("End (UTC, optional)", end);

        When("I save the notice");
        screen.Press("Add notice");

        Then("I expect a specific error and no API call");
        screen.Alert.Should().Contain(expectedError);
        called.Should().BeFalse();
    }

    [Theory(DisplayName = "Notices page should preserve the draft when the api returns ")]
    [InlineData(System.Net.HttpStatusCode.BadRequest, "The server rejected the schedule.")]
    [InlineData(System.Net.HttpStatusCode.InternalServerError, "Could not save the notice.")]
    public void Test9(System.Net.HttpStatusCode status, string expectedMessage)
    {
        Given("the API refuses to save a valid draft");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([]),
            CreateNotice = _ => throw new HttpRequestException("The server rejected the schedule.", null, status),
        });
        var screen = this.Show<Notices>();
        screen.Type("Title", "Keep this draft");
        screen.Type("Content (HTML)", "<p>Text</p>");

        When("I save it");
        screen.Press("Add notice");

        Then("I expect an error and the draft still ready to retry");
        screen.Alert.Should().Contain(expectedMessage);
        screen.Field("Title").Value.Should().Be("Keep this draft");
        screen.EnabledButtons.Should().Contain("Add notice");
    }

    [Fact(DisplayName = "Notices page should cancel deletion and retain a notice when deletion fails")]
    public void Test10()
    {
        Given("the API has a saved notice but cannot delete it");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([Live]),
            DeleteNotice = _ => throw new HttpRequestException("Unavailable"),
        });
        var screen = this.Show<Notices>();
        screen.Row("Welcome").Press("Delete");
        screen.Row("Welcome").Press("Cancel");
        screen.Row("Welcome").Press("Delete");

        When("I confirm deletion after cancelling once");
        screen.Row("Welcome").Press("Confirm delete");

        Then("I expect the notice to remain and the failure to be shown");
        screen.Table.Rows.Should().ContainSingle(row => row[0] == "Welcome");
        screen.Alert.Should().Contain("Could not delete");
    }

    [Fact(DisplayName = "Notices page should add an uploaded image tag to the unsaved draft")]
    public void Test11()
    {
        Given("a saved notice and a valid image");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([Live]),
            UploadNoticeImage = (id, image, type) =>
            {
                id.Should().Be(Live.Id);
                type.Should().Be("image/png");
                image.ReadByte().Should().Be(137);
                return Task.FromResult(new NoticeImageUpload("/web/notice/image/notice-1/image-1"));
            },
        });
        var screen = this.Show<Notices>();
        screen.Row("Welcome").Press("Edit");

        When("I upload a PNG");
        screen.Attach("Add an image", InputFileContent.CreateFromBinary([137, 80, 78, 71], "picture.png", contentType: "image/png"));

        Then("I expect its tag in the editor and an instruction to save again");
        screen.Field("Content (HTML)").Value.Should().Contain("/web/notice/image/notice-1/image-1");
        screen.Status.Should().Contain("Save changes");
    }

    [Theory(DisplayName = "Notices page should reject an upload that has ")]
    [InlineData("an unsupported type", "image/gif", 1)]
    [InlineData("no bytes", "image/png", 0)]
    [InlineData("more than two megabytes", "image/png", 2097153)]
    public void Test12(string _, string contentType, int size)
    {
        Given("a saved notice and an image that cannot be uploaded");
        var uploaded = false;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([Live]),
            UploadNoticeImage = (_, _, _) => { uploaded = true; return Task.FromResult(new NoticeImageUpload("/image")); },
        });
        var screen = this.Show<Notices>();
        screen.Row("Welcome").Press("Edit");

        When("I select the image");
        screen.Attach("Add an image", InputFileContent.CreateFromBinary(new byte[size], "picture", contentType: contentType));

        Then("I expect a format or size error before the API call");
        screen.Alert.Should().Contain("Choose a PNG");
        uploaded.Should().BeFalse();
    }

    [Theory(DisplayName = "Notices page should say why an upload failed when ")]
    [InlineData("the server refused the image", HttpStatusCode.BadRequest, "A notice can have at most 10 images.")]
    [InlineData("the server has a problem", HttpStatusCode.InternalServerError, "Could not upload the image. Is the API running?")]
    public void Test13(string _, HttpStatusCode statusCode, string expected)
    {
        Given("a saved notice and a server that turns the image away");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([Live]),
            UploadNoticeImage = (_, _, _) => throw new HttpRequestException("A notice can have at most 10 images.", null, statusCode),
        });
        var screen = this.Show<Notices>();
        screen.Row("Welcome").Press("Edit");

        When("I upload a PNG");
        screen.Attach("Add an image", InputFileContent.CreateFromBinary([137, 80, 78, 71], "picture.png", contentType: "image/png"));

        Then("I expect that reason");
        screen.Alert.Should().Be(expected);
    }

    [Theory(DisplayName = "Notices page should show a change as done, without asking for the list again, after ")]
    [InlineData("adding a notice")]
    [InlineData("deleting a notice")]
    public void Test14(string change)
    {
        Given("a server that lists one notice, and then can't list them any more");
        var lists = 0;
        var saves = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => lists++ == 0
                ? Task.FromResult<IReadOnlyList<NoticeRecord>>([Live])
                : throw new HttpRequestException("Unavailable"),
            CreateNotice = notice =>
            {
                saves++;
                return Task.FromResult(new NoticeRecord("notice-2", notice.Title, notice.Html, notice.StartsAt, notice.EndsAt));
            },
            DeleteNotice = _ => Task.CompletedTask,
        });
        var screen = this.Show<Notices>();
        var isAdding = change == "adding a notice";
        if (isAdding)
        {
            screen.Type("Title", "Maintenance");
            screen.Type("Content (HTML)", "<p>Tomorrow</p>");
        }
        else
        {
            screen.Row("Welcome").Press("Delete");
        }

        When("I make the change");
        screen.Press(isAdding ? "Add notice" : "Confirm delete");

        Then("I expect it confirmed and in the list, so nobody makes it twice");
        screen.Alert.Should().BeNull();
        screen.Status.Should().Be(isAdding ? "Notice added." : "Deleted Welcome.");
        screen.Table.Rows.Select(row => row[0]).Should().Equal(isAdding ? ["Maintenance", "Welcome"] : []);
        saves.Should().Be(isAdding ? 1 : 0);
    }

    [Theory(DisplayName = "Notices page should say what may have happened when ")]
    [InlineData("the server takes too long to save", HttpStatusCode.GatewayTimeout, "The server took too long to answer, so the change may or may not be saved. Reload the page to check before you try again.")]
    [InlineData("someone else deleted the notice", HttpStatusCode.NotFound, "This notice no longer exists. Reload the page to see the current ones.")]
    public void Test15(string _, HttpStatusCode statusCode, string expected)
    {
        Given("a saved notice, and a server that answers the change like that");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Notices = () => Task.FromResult<IReadOnlyList<NoticeRecord>>([Live]),
            UpdateNotice = (_, _) => throw new HttpRequestException("Failed", null, statusCode),
        });
        var screen = this.Show<Notices>();
        screen.Row("Welcome").Press("Edit");

        When("I save the notice");
        screen.Press("Save changes");

        Then("I expect to be told, so I check before I save it again");
        screen.Alert.Should().Be(expected);
        screen.EnabledButtons.Should().Contain("Save changes");
    }
}
