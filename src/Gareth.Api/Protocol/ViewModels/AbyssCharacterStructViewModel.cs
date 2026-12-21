using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record AbyssCharacterStructViewModel(string CharacterId, long MasterAbyssId, long MasterCharacterId, int UseCount)
{
    public static IReadOnlyList<AbyssCharacterStructViewModel> Of(AbyssRecord abyss) =>
        [.. abyss.Characters.Select(character =>
            new AbyssCharacterStructViewModel(character.CharacterId, abyss.MasterAbyssId, character.MasterCharacterId, character.UseCount))];
}
