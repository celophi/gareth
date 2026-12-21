namespace Gareth.Api.Ggl;

public sealed record GglMigrationRequestViewModel(string? MigrationToken, string? SrcUuid, string? DeviceId, string? Token, string? DstUuid);
