using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Friends;
using Gareth.Domain.Invites;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public Player WithoutServerTies() => new(PartsWithoutServerTies());

    public Player ReplacedBy(Player imported, long expectedVersion)
    {
        if (Version != expectedVersion)
        {
            throw new GameException(
                GameErrorType.AccountTransferChanged, $"The player is at version {Version}; the import was prepared at version {expectedVersion}.");
        }

        if (imported.ImportProblem() is { } problem)
        {
            throw new GameException(GameErrorType.AccountTransferInvalid, problem);
        }

        return new Player(imported.PartsWithoutServerTies() with { Number = Number, Version = Version });
    }

    private PlayerParts PartsWithoutServerTies() => _parts with
    {
        LaunchBonusesIssued = LaunchBonusesIssued,
        Profile = Profile,
        Region = Region,
        Rank = Rank,
        QuestLog = new QuestLog(_questLog.Chapters, null, null),
        RankingLog = new RankingLog(_rankingLog.Records.Select(record => record with { ReportedUserIds = [] })),
        HelperLog = HelperLog.Empty,
        Invitation = new Invitation(null, _invitation.Issued),
    };

    private string? ImportProblem()
    {
        if (RegisteredAt <= DateTimeOffset.UnixEpoch)
        {
            return "The player save has no registration date.";
        }

        if (!_wallet.IsWithinLimits)
        {
            return "The player save has an amount below zero or above the game's limit.";
        }

        return IdProblem("character", Roster.IdPrefix, AllCharacters().Select(character => character.CharacterId), CharacterSeq)
            ?? IdProblem("equipment", Armory.IdPrefix, Equipments.Select(equipment => equipment.EquipmentId), EquipmentSeq)
            ?? IdProblem("memory gem", MemoryGemCase.IdPrefix, MemoryGems.Select(gem => gem.MemoryGemId), MemoryGemSeq);
    }

    private static string? IdProblem(string kind, string prefix, IEnumerable<string> ids, int sequence)
    {
        List<string> all = [.. ids];
        if (all.Distinct(StringComparer.Ordinal).Count() != all.Count)
        {
            return $"The player save has the same {kind} id twice.";
        }

        return RecordIds.HighestOf(all, prefix) > sequence
            ? $"The player save would give a new {kind} an id that is already used."
            : null;
    }
}
