namespace Gareth.Api.Quests;

public sealed record GameplayOptions
{
    public const string Section = "Gameplay";

    public bool ChargeStamina { get; init; }
}
