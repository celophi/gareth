using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class PartyBookMapping
{
    public static PlayerDataModel WithPartyBook(this PlayerDataModel data, Player player) => data with
    {
        Parties = player.Parties is null ? null : [.. player.Parties.Select(party => new PartyDataModel
        {
            PartyId = party.PartyId,
            Slots = [.. party.Slots.Select(slot => new PartySlotDataModel
            {
                MainCharacterId = slot.MainCharacterId,
                SubCharacterId = slot.SubCharacterId,
                MainScore = slot.MainScore,
                SubScore = slot.SubScore,
            })],
            MasterItemIds = [.. party.MasterItemIds],
            MasterUserTitleId = party.MasterUserTitleId,
            MasterUserTitleIdForEfficacy = party.MasterUserTitleIdForEfficacy,
            Score = party.Score,
        })],
        SelectedPartyId = player.SelectedPartyId,
        MultiParties = player.MultiParties is null ? null : [.. player.MultiParties.Select(party => new MultiPartyDataModel
        {
            PartyId = party.PartyId,
            Slots = [.. party.Slots.Select(slot => new MultiPartySlotDataModel { CharacterId = slot.CharacterId, Score = slot.Score })],
            MasterItemIds = [.. party.MasterItemIds],
            MasterUserTitleId = party.MasterUserTitleId,
            MasterUserTitleIdForEfficacy = party.MasterUserTitleIdForEfficacy,
            Score = party.Score,
        })],
        SelectedMultiPartyId = player.SelectedMultiPartyId,
        SupportSlots = player.SupportSlots is null ? null : [.. player.SupportSlots.Select(slot => new SupportPartySlotDataModel
        {
            Attribute = slot.Attribute,
            CharacterId = slot.CharacterId,
            Score = slot.Score,
        })],
    };

    public static PartyBook PartyBookOf(PlayerDataModel data) => new(
        data.Parties is null ? null : [.. data.Parties.Select(party => new Party(
            party.PartyId,
            party.Slots.Select(slot => new PartySlot(
                slot.MainCharacterId,
                slot.SubCharacterId,
                slot.MainScore,
                slot.SubScore)).ToList(),
            party.MasterItemIds,
            party.MasterUserTitleId,
            party.MasterUserTitleIdForEfficacy,
            party.Score))],
        data.SelectedPartyId,
        data.MultiParties is null ? null : [.. data.MultiParties.Select(party => new MultiParty(
            party.PartyId,
            [.. party.Slots.Select(slot => new MultiPartySlot(slot.CharacterId, slot.Score))],
            party.MasterItemIds,
            party.MasterUserTitleId,
            party.MasterUserTitleIdForEfficacy,
            party.Score))],
        data.SelectedMultiPartyId,
        data.SupportSlots is null ? null : [.. data.SupportSlots.Select(slot => new SupportPartySlot(slot.Attribute, slot.CharacterId, slot.Score))]);
}
