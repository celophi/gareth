namespace Gareth.Api.Tests.TestModels;

public record TestImportAccountRequestViewModel
{
    public string? Uuid { get; set; }

    public long? AccountNumber { get; set; }

    public string? DeviceId { get; set; }

    public string? DevicePublicKey { get; set; }
}
