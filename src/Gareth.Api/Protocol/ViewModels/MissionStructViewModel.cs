using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public record MissionStructViewModel(long MasterMissionId, int Progress, int Status);
