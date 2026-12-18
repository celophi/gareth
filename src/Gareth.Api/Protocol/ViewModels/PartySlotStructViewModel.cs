using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record PartySlotStructViewModel(string MainCharacterId, string SubCharacterId, long MainScore, long SubScore);
