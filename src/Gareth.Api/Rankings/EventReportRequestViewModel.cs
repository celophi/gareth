namespace Gareth.Api.Rankings;

public sealed record EventReportRequestViewModel(long? MasterEventId, long? TargetUserId, string? Hdr);
