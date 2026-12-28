using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyCollection<CharacterProgress> StarterProgress => _roster.StarterProgress;

    public long CompanionMasterCharacterId => _roster.CompanionMasterCharacterId;

    public CharacterSet SetCharacters(IReadOnlyList<CharacterChange> changes, IMasterDataProvider masterDataProvider) =>
        new([.. _roster.SetCharacters(changes, Profile.Gender, RegisteredAt, masterDataProvider).Select(CharacterOf).Select(ViewOf)]);

    public CharacterRefine RefineCharacter(
        string characterId, IReadOnlyList<Balance> tomes, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var character = CharacterOf(characterId);
        var exp = Roster.ExpOfTomes(characterId, tomes, masterDataProvider);

        _wallet.SpendItems(tomes);
        _roster.GainExp(character, exp, masterDataProvider);

        IReadOnlyList<MissionCount> counts =
        [
            .. tomes.GroupBy(tome => tome.MasterId).Select(group => new MissionCount(
                MissionTypes.RefineCharacterWithItem, group.Sum(tome => tome.Quantity), mission => mission.ConditionA == group.Key)),
        ];

        RecordMissions(counts);

        return new CharacterRefine(ViewOf(CharacterOf(characterId)), [.. tomes.Select(tome => tome.MasterId).Distinct().Select(Items.Of)]);
    }

    public CharacterRefine RefineCharacterStatus(string characterId, IReadOnlyList<Balance> serums, IMasterDataProvider masterDataProvider)
    {
        var character = CharacterOf(characterId);
        var statusItems = Roster.StatusItemsAfter(character, serums, masterDataProvider);

        _wallet.SpendItems(serums);
        _roster.SetStatusItems(character, statusItems);

        return new CharacterRefine(ViewOf(CharacterOf(characterId)), [.. serums.Select(serum => serum.MasterId).Distinct().Select(Items.Of)]);
    }

    private IReadOnlyList<CharacterRecord> GrowParty(
        IReadOnlyList<QuestPartyMember> members, int exp, IMasterDataProvider masterDataProvider)
    {
        List<string> characterIds =
            [.. members.Select(member => member.CharacterId).Where(characterId => !string.IsNullOrEmpty(characterId)).Distinct()];

        foreach (var characterId in characterIds.Where(_ => exp > 0))
        {
            _roster.GainExp(CharacterOf(characterId), exp, masterDataProvider);
        }

        return [.. characterIds.Select(CharacterOf)];
    }
}
