using System.Net;
using System.Text;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Testing;

namespace Gareth.Tests.Services;

public sealed class GarethApiGiftsClientTests : IDisposable
{
    private static readonly GiftSending Tomes = new(GiftKind.Item, 1020001, 25, 430000000002);

    private readonly GarethApiClient _apiClient;
    private readonly StubHttpMessageHandler _apiStub;

    private HttpStatusCode _statusCode = HttpStatusCode.OK;
    private string _responseContent = """{"sentCount":1,"missedUserIds":[]}""";

    public GarethApiGiftsClientTests()
    {
        _apiStub = new StubHttpMessageHandler(() => new HttpResponseMessage(_statusCode)
        {
            Content = new StringContent(_responseContent, Encoding.UTF8, "application/json"),
        });
        _apiClient = new GarethApiClient(new HttpClient(_apiStub) { BaseAddress = new Uri("https://api.example/") });
    }

    public void Dispose() => _apiStub.Dispose();

    [Fact(DisplayName = "Gareth api client should get the gifts and reasons to choose from")]
    public async Task Test1()
    {
        Given("the api offers one item and one reason");
        _responseContent = """
            {
              "gifts": [{ "kind": "Item", "itemId": 1020001, "name": "Experience Tome (S)", "category": "Experience Tomes", "mostAtOnce": 99999 }],
              "reasons": [{ "masterReasonId": 430000000002, "text": "Reward" }]
            }
            """;

        When("I list the gift options");
        var options = await _apiClient.ListGiftOptionsAsync(Xunit.TestContext.Current.CancellationToken);

        Then("I expect a get from the admin gifts endpoint, and what it offers");
        _apiStub.Requests.Should().ContainSingle().Which.RequestUri.Should().Be(new Uri("https://api.example/admin/gifts"));
        options.Gifts.Should().Equal(new GiftOption(GiftKind.Item, 1020001, "Experience Tome (S)", "Experience Tomes", 99999));
        options.Reasons.Should().Equal(new GiftReasonOption(430000000002, "Reward"));
    }

    [Fact(DisplayName = "Gareth api client should post a gift for one player to that player's gifts endpoint")]
    public async Task Test2()
    {
        When("I send 25 tomes to one player");
        var delivery = await _apiClient.SendGiftAsync(1000001, Tomes, Xunit.TestContext.Current.CancellationToken);

        Then("I expect one post of the gift, and the delivery");
        var request = _apiStub.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.RequestUri.Should().Be(new Uri("https://api.example/admin/accounts/1000001/gifts"));
        (await request.Content!.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken))
            .Should().Be("""{"kind":"Item","itemId":1020001,"count":25,"masterReasonId":430000000002}""");
        delivery.SentCount.Should().Be(1);
    }

    [Fact(DisplayName = "Gareth api client should post a gift for everyone to the gifts endpoint and return who it missed")]
    public async Task Test3()
    {
        Given("the api reached two players and missed one");
        _responseContent = """{"sentCount":2,"missedUserIds":[1000003]}""";

        When("I send 25 tomes to everyone");
        var delivery = await _apiClient.SendGiftToEveryoneAsync(Tomes, Xunit.TestContext.Current.CancellationToken);

        Then("I expect one post of the gift, and the player it missed");
        var request = _apiStub.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.RequestUri.Should().Be(new Uri("https://api.example/admin/gifts"));
        delivery.SentCount.Should().Be(2);
        delivery.MissedUserIds.Should().Equal(1000003);
    }

    [Fact(DisplayName = "Gareth api client should give the server's reason when it refuses a gift")]
    public async Task Test4()
    {
        Given("the api refuses the gift");
        _statusCode = HttpStatusCode.BadRequest;
        _responseContent = """{"type":"GiftNotOffered","title":"This gift cannot be sent.","status":400}""";

        When("I send the gift");
        var send = () => _apiClient.SendGiftAsync(1000001, Tomes, Xunit.TestContext.Current.CancellationToken);

        Then("I expect an error with that reason");
        await send.Should().ThrowAsync<HttpRequestException>().WithMessage("*This gift cannot be sent.*");
    }

    [Theory(DisplayName = "Gareth api client should fail with a useful error when the api answers with nothing to ")]
    [InlineData("the gift options")]
    [InlineData("a sent gift")]
    public async Task Test5(string operation)
    {
        Given("the api answers with null");
        _responseContent = "null";

        When("I ask for a gift result");
        Func<Task> call = operation == "a sent gift"
            ? async () => { await _apiClient.SendGiftAsync(1000001, Tomes); }
            : async () => { await _apiClient.ListGiftOptionsAsync(); };

        Then("I expect an http request error");
        await call.Should().ThrowAsync<HttpRequestException>();
    }
}
