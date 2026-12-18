using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record MissionStructViewModel(long MasterMissionId, int Progress, int Status);
