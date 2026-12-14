using System.Net;
using System.Text;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Testing;

namespace Gareth.Tests.Unit.Providers;

public sealed class GarethApiClientTests : IDisposable
{
    private readonly GarethApiClient _apiClient;

    private readonly StubHttpMessageHandler _apiStub;

    private HttpStatusCode _statusCode = HttpStatusCode.OK;
    private string _responseContent = """
        {
          "version": "1.0.0",
          "accountCount": 3,
          "signingKeyFingerprint": "9f86d081884c7d65",
          "serverHash": "gareth",
          "catalogHash": null,
          "maintenanceEnabled": false
        }
        """;

    public GarethApiClientTests()
    {
        _apiStub = new StubHttpMessageHandler(() => new HttpResponseMessage(_statusCode)
        {
            Content = new StringContent(_responseContent, Encoding.UTF8, "application/json"),
        });

        _apiClient = new GarethApiClient(new HttpClient(_apiStub)
        {
            BaseAddress = new Uri("https://api.example/"),
        });
    }

    public void Dispose() => _apiStub.Dispose();

    [Fact(DisplayName = "Gareth api client should request the status from the admin status endpoint")]
    public async Task Test1()
    {
        When("I get the status");
        await _apiClient.GetStatusAsync(Xunit.TestContext.Current.CancellationToken);

        Then("I expect one request to the admin status endpoint");
        var request = _apiStub.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Get);
        request.RequestUri.Should().Be(new Uri("https://api.example/admin/status"));
    }

    [Fact(DisplayName = "Gareth api client should return the status the api responds with")]
    public async Task Test2()
    {
        When("I get the status");
        var status = await _apiClient.GetStatusAsync(Xunit.TestContext.Current.CancellationToken);

        Then("I expect the following status");
        status.Should().Be(new ServerStatus("1.0.0", 3, "9f86d081884c7d65", "gareth", null, false));
    }

    [Fact(DisplayName = "Gareth api client should ask for the given number of requests")]
    public async Task Test3()
    {
        Given("the api responds with no requests");
        _responseContent = "[]";

        When("I list 20 requests");
        await _apiClient.ListRequestsAsync(20, Xunit.TestContext.Current.CancellationToken);

        Then("I expect one request to the admin requests endpoint with the count");
        _apiStub.Requests.Should().ContainSingle().Which.RequestUri.Should().Be(new Uri("https://api.example/admin/requests?count=20"));
    }

    [Fact(DisplayName = "Gareth api client should return no accounts when the api responds with null")]
    public async Task Test4()
    {
        Given("the api responds with null");
        _responseContent = "null";

        When("I list the accounts");
        var accounts = await _apiClient.ListAccountsAsync(Xunit.TestContext.Current.CancellationToken);

        Then("I expect no accounts");
        accounts.Should().BeEmpty();
    }

    [Fact(DisplayName = "Gareth api client should throw when the api rejects the admin key")]
    public async Task Test5()
    {
        Given("the api rejects the admin key");
        _statusCode = HttpStatusCode.Unauthorized;

        When("I get the status");
        var getStatus = () => _apiClient.GetStatusAsync(Xunit.TestContext.Current.CancellationToken);

        Then("I expect an http request error");
        await getStatus.Should().ThrowAsync<HttpRequestException>();
    }
}
