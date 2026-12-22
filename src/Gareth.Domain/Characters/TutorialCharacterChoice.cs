namespace Gareth.Domain.Characters;

public sealed record TutorialCharacterChoice(CharacterRecord Character, bool IsNewlyConfirmed)
{
    public OwnedWeapons OwnedWeapons { get; init; } = OwnedWeapons.None;
}
