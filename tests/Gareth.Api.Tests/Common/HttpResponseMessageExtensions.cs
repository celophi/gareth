using System.Net;
using System.Net.Http.Json;
using Gareth.Api.ErrorHandling;
using Gareth.Api.Tests.TestModels.ErrorHandling;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Common;

public static class HttpResponseMessageExtensions
{
    private const string Because = "the response was {0} with content {1}";

    public static async Task<T> ReadContentAsAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(TestJson.Options))!;

    public static Task ShouldBeOkWithResponseAsync<T>(this HttpResponseMessage response, T expected) =>
        response.ShouldBeWithResponseAsync(HttpStatusCode.OK, expected);

    public static Task ShouldBeCreatedWithResponseAsync<T>(this HttpResponseMessage response, T expected) =>
        response.ShouldBeWithResponseAsync(HttpStatusCode.Created, expected);

    public static async Task ShouldBeWithResponseAsync<T>(this HttpResponseMessage response, HttpStatusCode statusCode, T expected)
    {
        var content = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(statusCode, Because, response.StatusCode, content);

        var actual = await response.Content.ReadFromJsonAsync<T>(TestJson.Options);
        actual.Should().BeEquivalentTo(expected, Because, response.StatusCode, content);
    }

    public static void ShouldBeOk(this HttpResponseMessage response) => response.ShouldHaveStatusCode(HttpStatusCode.OK);

    public static void ShouldBeCreated(this HttpResponseMessage response) => response.ShouldHaveStatusCode(HttpStatusCode.Created);

    public static void ShouldBeNotFound(this HttpResponseMessage response) => response.ShouldHaveStatusCode(HttpStatusCode.NotFound);

    public static void ShouldBeInternalServerError(this HttpResponseMessage response) =>
        response.ShouldHaveStatusCode(HttpStatusCode.InternalServerError);

    public static void ShouldHaveStatusCode(this HttpResponseMessage response, HttpStatusCode statusCode)
    {
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        response.StatusCode.Should().Be(statusCode, Because, response.StatusCode, content);
    }

    public static async Task ShouldBeTheFollowingServiceExceptionBadRequestAsync(
        this HttpResponseMessage response, string code, string description, string? detail = null)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (response.RequestMessage?.RequestUri?.AbsolutePath.StartsWith("/api/", StringComparison.Ordinal) == true
            && Enum.TryParse<GameErrorType>(code, out var errorType)
            && ClientErrorCodes.CodeOf(errorType) is { } clientCode)
        {
            await response.ShouldBeOkWithGameResponseAsync(new TestClientErrorResponseViewModel
            {
                Code = clientCode,
                Type = code,
                Title = description,
                Detail = detail,
            });

            return;
        }

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, Because, response.StatusCode, content);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetailsDataContract>();
        problemDetails.Should().BeEquivalentTo(
            new ProblemDetailsDataContract
            {
                Type = code,
                Title = description,
                Detail = detail,
                Status = (int)HttpStatusCode.BadRequest,
            },
            Because,
            response.StatusCode,
            content);
    }

    private sealed class ProblemDetailsDataContract
    {
        public string? Type { get; init; }

        public string? Title { get; init; }

        public int? Status { get; init; }

        public string? Detail { get; init; }
    }
}
