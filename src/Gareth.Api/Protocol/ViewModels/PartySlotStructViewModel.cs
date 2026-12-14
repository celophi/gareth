using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public record PartySlotStructViewModel(string MainCharacterId, string SubCharacterId, long MainScore, long SubScore);
