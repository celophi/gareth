using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.RequestLog;

namespace Gareth.Api.Tests.Behavioral.Admin;

public class AdminRequestsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IRequestLogProvider> _requestLogProviderMock;

    private readonly List<RequestLogDataModel> _entries =
    [
        new()
        {
            At = Defaults.UtcNow,
            Method = "POST",
            Path = "/api/title/start",
            StatusCode = 200,
            Duration = TimeSpan.FromMilliseconds(12.34),
            PlayerId = Defaults.PlayerId,
        },
        new()
        {
            At = Defaults.UtcNow.AddSeconds(-5),
            Method = "GET",
            Path = "/maintenance",
            StatusCode = 200,
            Duration = TimeSpan.FromMilliseconds(0.5),
            PlayerId = null,
        },
    ];

    public AdminRequestsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _requestLogProviderMock = webApplicationFactory.Mock<IRequestLogProvider>();
        _requestLogProviderMock
            .Setup(a => a.ListNewestFirstAsync(It.IsAny<int>()))
            .ReturnsAsync(() => _entries);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin requests should return the logged requests with durations in milliseconds")]
    public async Task Test1()
    {
        When("I list the requests");
        var response = await ListRequestsAsync("/admin/requests");

        Then("I expect the response to be ok with the following requests");
        await response.ShouldBeOkWithResponseAsync(new List<TestRequestLogEntry>
        {
            new()
            {
                At = new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.Zero),
                Method = "POST",
                Path = "/api/title/start",
                StatusCode = 200,
                DurationMilliseconds = 12.3,
                PlayerId = "1000001",
                Body = null,
                ClientAddress = null,
            },
            new()
            {
                At = new DateTimeOffset(2026, 12, 13, 9, 29, 55, TimeSpan.Zero),
                Method = "GET",
                Path = "/maintenance",
                StatusCode = 200,
                DurationMilliseconds = 0.5,
                PlayerId = null,
                Body = null,
                ClientAddress = null,
            },
        });
    }

    [Theory(DisplayName = "Admin requests should ask the log for ")]
    [InlineData("100 requests when no count is given", "/admin/requests", 100)]
    [InlineData("the given count", "/admin/requests?count=20", 20)]
    [InlineData("at most 500 requests", "/admin/requests?count=100000", 500)]
    [InlineData("at least 1 request", "/admin/requests?count=0", 1)]
    public async Task Test2(string _, string path, int expectedCount)
    {
        When("I list the requests");
        await ListRequestsAsync(path);

        Then("I expect the log to have been asked for the expected number of requests");
        _requestLogProviderMock.Verify(a => a.ListNewestFirstAsync(expectedCount), Times.Once());
    }

    #region Helpers

    private Task<HttpResponseMessage> ListRequestsAsync(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Admin-Key", Defaults.AdminKey);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
