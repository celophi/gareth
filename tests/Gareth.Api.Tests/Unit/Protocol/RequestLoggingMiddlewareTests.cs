using Gareth.Api.Protocol;
using Gareth.Application.Operations;
using Gareth.Domain.Operations;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Gareth.Api.Tests.Unit.Protocol;

public sealed class RequestLoggingMiddlewareTests
{
    [Fact(DisplayName = "Request logging should record the request without its body, and log no warning, when the body does not arrive whole")]
    public async Task Test1()
    {
        Given("a POST whose body breaks off before its end");
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/";
        context.Request.Body = new BrokenOffStream();
        var requestLog = new Mock<IRequestLogService>();
        RequestRecord? recorded = null;
        requestLog.Setup(log => log.RecordAsync(It.IsAny<RequestRecord>())).Callback<RequestRecord>(record => recorded = record).Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<RequestLoggingMiddleware>>();
        logger.Setup(log => log.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        var middleware = new RequestLoggingMiddleware(_ => Task.CompletedTask, logger.Object);

        When("the middleware records it");
        await middleware.InvokeAsync(context, requestLog.Object, TimeProvider.System);

        Then("I expect the request recorded with a note in place of its body, and no warning");
        recorded.Should().NotBeNull();
        recorded!.Body.Should().Be("(not recorded: the body did not arrive whole)");
        logger.Verify(
            log => log.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }
}
