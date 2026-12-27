using Gareth.Domain.Notices;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Notices;

public class NoticeTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 9, 0, 0, TimeSpan.FromHours(2));

    [Fact(DisplayName = "Notice should be written with a trimmed title and UTC times")]
    public void Test1()
    {
        Given("a draft with spaces around its title and times two hours ahead of UTC");
        var draft = Draft() with { Title = "  Opening  ", EndsAt = Start.AddDays(1) };

        When("I write it");
        var notice = Notice.Write("notice", draft);

        Then("I expect the tidy version");
        notice.Should().Be(new Notice("notice", "Opening", "<p>Hello</p>", Start.ToUniversalTime(), Start.AddDays(1).ToUniversalTime()));
        notice.StartsAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Theory(DisplayName = "Notice should refuse ")]
    [InlineData("no title", null, 10, true, 1, "Give the notice a title of at most 160 characters.")]
    [InlineData("a blank title", 0, 10, true, 1, "Give the notice a title of at most 160 characters.")]
    [InlineData("a title over 160 characters", 161, 10, true, 1, "Give the notice a title of at most 160 characters.")]
    [InlineData("no text", 10, null, true, 1, "Notice HTML must be at most 20000 characters.")]
    [InlineData("a text over 20,000 characters", 10, 20_001, true, 1, "Notice HTML must be at most 20000 characters.")]
    [InlineData("no start", 10, 10, false, 1, "Give the notice a start time.")]
    [InlineData("an end at its start", 10, 10, true, 0, "The end time must be later than the start time.")]
    [InlineData("an end before its start", 10, 10, true, -1, "The end time must be later than the start time.")]
    public void Test2(string _, int? titleLength, int? htmlLength, bool hasStart, int minutesLong, string expected)
    {
        Given("a draft with that problem");
        var draft = new NoticeDraft(
            titleLength is { } title ? new string('t', title) : null,
            htmlLength is { } html ? new string('h', html) : null,
            hasStart ? Start : default,
            Start.AddMinutes(minutesLong));

        When("I write it");
        var write = () => Notice.Write("notice", draft);

        Then("I expect it refused by name");
        write.Should().Throw<GameException>().Which.Should().Match<GameException>(
            refusal => refusal.ErrorType == GameErrorType.NoticeInvalid && refusal.Details == expected);
    }

    [Theory(DisplayName = "Notice should be active or not ")]
    [InlineData("just before its start", -1, false)]
    [InlineData("at its start", 0, true)]
    [InlineData("just before its end", 59, true)]
    [InlineData("at its end", 60, false)]
    public void Test3(string _, int minutesFromStart, bool expected)
    {
        Given("a notice that lasts an hour");
        var notice = Notice.Write("notice", Draft() with { EndsAt = Start.AddHours(1) });

        When("I ask whether it is active then");
        var isActive = notice.IsActiveAt(Start.AddMinutes(minutesFromStart));

        Then("I expect a start to count and an end not to");
        isActive.Should().Be(expected);
    }

    [Fact(DisplayName = "Notice should stay active when it has no end")]
    public void Test4()
    {
        Given("a notice without an end");
        var notice = Notice.Write("notice", Draft());

        When("I ask whether it is active years later");
        var isActive = notice.IsActiveAt(Start.AddYears(9));

        Then("I expect it to be");
        isActive.Should().BeTrue();
    }

    [Theory(DisplayName = "Notice should take a picture of the kind it says it is: ")]
    [InlineData("a PNG", "image/png", "image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 0 })]
    [InlineData("a JPEG", "image/jpeg", "image/jpeg", new byte[] { 0xff, 0xd8, 0xff, 0 })]
    [InlineData("a WebP", "image/webp", "image/webp", new byte[] { 82, 73, 70, 70, 0, 0, 0, 0, 87, 69, 66, 80 })]
    [InlineData("a PNG whose type has capitals and a parameter", " Image/PNG ; name=a", "image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })]
    public void Test5(string _, string contentType, string expectedType, byte[] data)
    {
        Given("a notice with nine images");
        var notice = Notice.Write("notice", Draft());

        When("I attach the picture");
        var image = notice.Attach("picture", contentType, data, imageCount: 9);

        Then("I expect it kept with its type, and an address on its notice");
        image.Should().BeEquivalentTo(new NoticeImage("picture", "notice", expectedType, data));
        image.Path.Should().Be("/web/notice/image/notice/picture");
    }

    [Theory(DisplayName = "Notice should refuse a picture that is ")]
    [InlineData("without a type", null, 0, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, "Upload a PNG, JPEG, or WebP image.")]
    [InlineData("of another kind", "image/gif", 0, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, "Upload a PNG, JPEG, or WebP image.")]
    [InlineData("empty", "image/png", 0, new byte[0], "The file does not match its image type.")]
    [InlineData("a sound file that starts like a WebP", "image/webp", 0, new byte[] { 82, 73, 70, 70, 0, 0, 0, 0, 87, 65, 86, 69 }, "The file does not match its image type.")]
    [InlineData("too short to be a WebP", "image/webp", 0, new byte[] { 82, 73, 70, 70 }, "The file does not match its image type.")]
    [InlineData("its eleventh", "image/png", 10, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, "A notice can have at most 10 images. Remove one from the text and save, then upload again.")]
    public void Test6(string _, string? contentType, int imageCount, byte[] data, string expected)
    {
        Given("a notice with that many images");
        var notice = Notice.Write("notice", Draft());

        When("I attach the picture");
        var attach = () => notice.Attach("picture", contentType, data, imageCount);

        Then("I expect it refused by name");
        attach.Should().Throw<GameException>().Which.Should().Match<GameException>(
            refusal => refusal.ErrorType == GameErrorType.NoticeInvalid && refusal.Details == expected);
    }

    private static NoticeDraft Draft() => new("Opening", "<p>Hello</p>", Start, null);
}
