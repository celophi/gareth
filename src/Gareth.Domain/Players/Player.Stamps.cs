namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const long PresetStampGroupId = 63002000101;

    public IReadOnlyList<long> StampGroupIds =>
        [PresetStampGroupId, .. Profile.StampGroupIds.Where(stampGroupId => stampGroupId != PresetStampGroupId)];

    private void AddStampGroup(long masterMultiStampGroupId) =>
        Profile = StampGroupIds.Contains(masterMultiStampGroupId)
            ? Profile
            : Profile with { StampGroupIds = [.. Profile.StampGroupIds, masterMultiStampGroupId] };
}
