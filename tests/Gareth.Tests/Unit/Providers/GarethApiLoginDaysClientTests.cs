using System.Net;
using System.Text;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Testing;

namespace Gareth.Tests.Unit.Providers;

public sealed class GarethApiLoginDaysClientTests
{
    [Fact(DisplayName = "Gareth api client should put a guarded login day change at the account route")]
    public async Task Test1()
    {
        Given("the server responds with the updated login count");
        using var apiStub = new StubHttpMessageHandler(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"userId":1000001,"name":"Quilta","lucre":1200,"freeCrystals":80,"loginDays":30}""", Encoding.UTF8, "application/json"),
        });
        var client = new GarethApiClient(new HttpClient(apiStub) { BaseAddress = new Uri("https://api.example/") });

        When("I raise login days from fourteen to thirty");
        var account = await client.SetLoginDaysAsync(1000001, new AccountBalanceChange(14, 30), Xunit.TestContext.Current.CancellationToken);

        Then("I expect the guarded request and the updated count");
        var request = apiStub.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Put);
        request.RequestUri.Should().Be(new Uri("https://api.example/admin/accounts/1000001/login-days"));
        (await request.Content!.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken))
            .Should().Be("""{"expectedAmount":14,"amount":30}""");
        account.LoginDays.Should().Be(30);
    }
}
