using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int CharacterExtendsType = 1;
    public const int MemoryGemExtendsType = 2;
    public const int EquipmentExtendsType = 3;

    private const string OverPossessionReasonDefine = "GIFT_OVER_POSSESSION_REASON_ID";

    private static readonly Dictionary<int, (string Name, string Prefix)> PossessionKinds = new()
    {
        [CharacterExtendsType] = ("character", "CHARACTER"),
        [MemoryGemExtendsType] = ("memory gem", "MEMORY_GEM"),
        [EquipmentExtendsType] = ("equipment", "EQUIPMENT"),
    };

    public PossessionExtensions Extensions { get; private set; }

    public IReadOnlyList<GiftRecord> Gifts => _gifts;

    public IReadOnlyList<GiftRecord> UnreceivedGifts => [.. _gifts.Where(gift => !gift.IsReceived)];

    public int CharacterLimit(IMasterDataProvider masterDataProvider) => PossessionLimit(CharacterExtendsType, masterDataProvider);

    public void ExtendPossession(int extendsType, IMasterDataProvider masterDataProvider)
    {
        if (!PossessionKinds.TryGetValue(extendsType, out var kind))
        {
            throw new GameException(GameErrorType.PossessionExtendInvalid, $"There is no box of type {extendsType}.");
        }

        var limit = PossessionLimit(extendsType, masterDataProvider);
        var maximum = (int)masterDataProvider.DefineValueOf($"{kind.Prefix}_MAX_POSSESSION_COUNT");
        if (limit >= maximum)
        {
            throw new GameException(
                GameErrorType.PossessionExtendLimitReached, $"The {kind.Name} box holds {limit}, which is the most it can hold.");
        }

        SpendGems((int)masterDataProvider.DefineValueOf($"{kind.Prefix}_EXTEND_POSSESSION_REQUIRED_GEM"), $"Extending the {kind.Name} box");
        Extensions = extendsType switch
        {
            CharacterExtendsType => Extensions with { Characters = Extensions.Characters + 1 },
            MemoryGemExtendsType => Extensions with { MemoryGems = Extensions.MemoryGems + 1 },
            _ => Extensions with { Equipments = Extensions.Equipments + 1 },
        };
    }

    public GiftReceipt ReceiveGifts(IReadOnlyList<string> giftIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<GiftRecord> received = [];
        List<CharacterRecord> characters = [];
        List<QuestRewardMasterInfo> rewards = [];

        foreach (var giftId in giftIds.Distinct())
        {
            var index = _gifts.FindIndex(gift => gift.GiftId == giftId && !gift.IsReceived);
            if (index < 0)
            {
                throw new GameException(GameErrorType.GiftNotFound, $"The player has no gift {giftId} to receive.");
            }

            var gift = _gifts[index];
            if (gift.RewardType == CharacterRewardType)
            {
                if (AllCharacters().Count + gift.ItemCount > CharacterLimit(masterDataProvider))
                {
                    continue;
                }

                var character = masterDataProvider.GetCharacter(gift.ItemId);
                characters.AddRange(Enumerable.Range(0, gift.ItemCount)
                    .Select(_ => GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now)));
            }
            else
            {
                rewards.Add(new QuestRewardMasterInfo(0, 0, gift.RewardType, gift.ItemId, gift.ItemCount));
            }

            _gifts[index] = gift with { ReceivedAt = now };
            received.Add(_gifts[index]);
        }

        return new GiftReceipt(received, characters, Grant(rewards, [], 0, now));
    }

    private (CharacterRecord? Character, GiftRecord? Gift) GrantCharacterOrGift(
        CharacterMasterInfo character, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (AllCharacters().Count < CharacterLimit(masterDataProvider))
        {
            return (GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now), null);
        }

        var gift = new GiftRecord(
            $"g{_gifts.Count + 1:D8}",
            CharacterRewardType,
            character.MasterCharacterId,
            1,
            masterDataProvider.DefineValueOf(OverPossessionReasonDefine),
            now);
        _gifts.Add(gift);

        return (null, gift);
    }

    private int PossessionLimit(int extendsType, IMasterDataProvider masterDataProvider)
    {
        var prefix = PossessionKinds[extendsType].Prefix;
        var start = (int)masterDataProvider.DefineValueOf($"{prefix}_MAX_POSSESSION_COUNT_DEFAULT");
        var extensions = extendsType switch
        {
            CharacterExtendsType => Extensions.Characters,
            MemoryGemExtendsType => Extensions.MemoryGems,
            _ => Extensions.Equipments,
        };

        return start == 0 ? int.MaxValue : start + (extensions * (int)masterDataProvider.DefineValueOf($"{prefix}_EXTEND_POSSESSION_COUNT"));
    }
}
