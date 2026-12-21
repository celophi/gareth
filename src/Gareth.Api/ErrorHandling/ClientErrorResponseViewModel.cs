namespace Gareth.Api.ErrorHandling;

public sealed record ClientErrorResponseViewModel(int Code, string Type, string Title, string? Detail);
