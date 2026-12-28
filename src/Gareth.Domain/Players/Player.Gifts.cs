using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int CharacterExtendsType = GiftBox.CharacterExtendsType;
    public const int MemoryGemExtendsType = GiftBox.MemoryGemExtendsType;
    public const int EquipmentExtendsType = GiftBox.EquipmentExtendsType;

    public PossessionExtensions Extensions => _giftBox.Extensions;

    public IReadOnlyList<GiftRecord> Gifts => _giftBox.Gifts;

    public IReadOnlyList<GiftRecord> GiftsAt(DateTimeOffset now) => _giftBox.GiftsAt(now);

    public int LastGiftNumber => _giftBox.LastGiftNumber;

    public int CharacterLimit(IMasterDataProvider masterDataProvider) => _giftBox.LimitOf(CharacterExtendsType, masterDataProvider);

    public int MemoryGemLimit(IMasterDataProvider masterDataProvider) => _giftBox.LimitOf(MemoryGemExtendsType, masterDataProvider);

    public void ExtendPossession(int extendsType, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var (gems, purpose) = _giftBox.PriceExtension(extendsType, masterDataProvider);
        _wallet.SpendGems(gems, purpose, purpose, now);
        _giftBox.Extend(extendsType);
    }

    public void SendGift(OperatorGift gift, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        gift.EnsureCanBeSent(masterDataProvider, now);
        _giftBox.Send(gift, now);
    }

    public GiftReceipt ReceiveGifts(IReadOnlyList<string> giftIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<GiftRecord> received = [];
        List<Reward> rewards = [];
        var memoryGemRoom = MemoryGemLimit(masterDataProvider) - MemoryGems.Count;
        var characterRoom = CharacterLimit(masterDataProvider) - AllCharacters().Count;

        foreach (var giftId in giftIds.Distinct())
        {
            var gift = _giftBox.GiftOf(giftId);
            if (gift.IsExpired(now))
            {
                continue;
            }

            if (gift.RewardType == RewardType.MemoryGem)
            {
                if (gift.ItemCount > memoryGemRoom)
                {
                    continue;
                }

                memoryGemRoom -= gift.ItemCount;
            }
            else if (gift.RewardType == RewardType.Character)
            {
                if (gift.ItemCount > characterRoom)
                {
                    continue;
                }

                characterRoom -= gift.ItemCount;
            }

            rewards.Add(new Reward(gift.RewardType, gift.ItemId, gift.ItemCount));
            received.Add(_giftBox.TakeOut(gift, now));
        }

        _giftBox.DropExpired(now);

        return new GiftReceipt(received, Grant(rewards, 0, masterDataProvider, now) with { TitleIds = [] });
    }

    private (IReadOnlyList<CharacterRecord> Kept, IReadOnlyList<GiftRecord> Held) KeepCharacters(
        IEnumerable<Balance> characters, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<CharacterRecord> kept = [];
        List<GiftRecord> held = [];

        foreach (var masterCharacterId in characters.SelectMany(character => Enumerable.Repeat(character.MasterId, character.Quantity)))
        {
            var character = masterDataProvider.GetCharacter(masterCharacterId);
            if (AllCharacters().Count < CharacterLimit(masterDataProvider))
            {
                kept.Add(GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now));
            }
            else
            {
                held.Add(_giftBox.Hold(RewardType.Character, character.MasterCharacterId, now));
            }
        }

        return (kept, held);
    }
}
