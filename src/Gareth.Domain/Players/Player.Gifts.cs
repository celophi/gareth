using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int CharacterExtendsType = GiftBox.CharacterExtendsType;
    public const int MemoryGemExtendsType = GiftBox.MemoryGemExtendsType;
    public const int EquipmentExtendsType = GiftBox.EquipmentExtendsType;

    public PossessionExtensions Extensions => _giftBox.Extensions;

    public IReadOnlyList<GiftRecord> Gifts => _giftBox.Gifts;

    public IReadOnlyList<GiftRecord> UnreceivedGifts => _giftBox.Unreceived;

    public int CharacterLimit(IMasterDataProvider masterDataProvider) => _giftBox.LimitOf(CharacterExtendsType, masterDataProvider);

    public int MemoryGemLimit(IMasterDataProvider masterDataProvider) => _giftBox.LimitOf(MemoryGemExtendsType, masterDataProvider);

    public void ExtendPossession(int extendsType, IMasterDataProvider masterDataProvider)
    {
        var (gems, purpose) = _giftBox.PriceExtension(extendsType, masterDataProvider);
        _wallet.SpendGems(gems, purpose);
        _giftBox.Extend(extendsType);
    }

    public GiftReceipt ReceiveGifts(IReadOnlyList<string> giftIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<GiftRecord> received = [];
        List<CharacterRecord> characters = [];
        List<QuestRewardMasterInfo> rewards = [];
        var memoryGemRoom = MemoryGemLimit(masterDataProvider) - MemoryGems.Count;

        foreach (var giftId in giftIds.Distinct())
        {
            var gift = _giftBox.UnreceivedGift(giftId);
            if (gift.RewardType == QuestRewardMasterInfo.MemoryGemRewardType)
            {
                if (gift.ItemCount > memoryGemRoom)
                {
                    continue;
                }

                memoryGemRoom -= gift.ItemCount;
                rewards.Add(new QuestRewardMasterInfo(0, 0, gift.RewardType, gift.ItemId, gift.ItemCount));
            }
            else if (gift.RewardType == CharacterRewardType)
            {
                if (AllCharacters().Count + gift.ItemCount > CharacterLimit(masterDataProvider))
                {
                    continue;
                }

                var character = masterDataProvider.GetCharacter(gift.ItemId);
                characters.AddRange(Enumerable.Range(0, gift.ItemCount)
                    .Select(_ => GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now)));
            }
            else if (gift.RewardType == QuestRewardMasterInfo.TitleRewardType)
            {
                AddTitle(gift.ItemId);
            }
            else
            {
                rewards.Add(new QuestRewardMasterInfo(0, 0, gift.RewardType, gift.ItemId, gift.ItemCount));
            }

            received.Add(_giftBox.MarkReceived(gift, now));
        }

        return new GiftReceipt(received, characters, Grant(rewards, [], 0, masterDataProvider, now));
    }

    private (CharacterRecord? Character, GiftRecord? Gift) GrantCharacterOrGift(
        CharacterMasterInfo character, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (AllCharacters().Count < CharacterLimit(masterDataProvider))
        {
            return (GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now), null);
        }

        return (null, _giftBox.Hold(CharacterRewardType, character.MasterCharacterId, masterDataProvider, now));
    }
}
