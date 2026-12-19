namespace Gareth.Domain.Characters;

public sealed class CharacterLevels(IReadOnlyList<int> requiredExp)
{
    public bool IsEmpty => requiredExp.Count == 0;

    public int MaxLevel => requiredExp.Count;

    public int TotalExpOf(int level) => requiredExp[Math.Clamp(level, 1, MaxLevel) - 1];

    public int LevelOf(int exp) => Math.Max(1, requiredExp.Count(required => required <= exp));
}
