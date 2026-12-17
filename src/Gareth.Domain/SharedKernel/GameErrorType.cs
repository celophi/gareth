using System.ComponentModel;

namespace Gareth.Domain.SharedKernel;

public enum GameErrorType
{
    [Description("The device public key is missing. Initialize must send the device's RSA public key as the token.")]
    DevicePublicKeyMissing,

    [Description("The device public key cannot be read. It must be an RSA public key in PEM form.")]
    DevicePublicKeyInvalid,

    [Description("The request is not signed with the device key of the account it names.")]
    SignatureInvalid,

    [Description("The request is too old, or its clock is wrong. Go back to the title screen to set the game's clock again.")]
    RequestExpired,

    [Description("The request was already received. Each request is accepted once.")]
    RequestRepeated,

    [Description("The request does not name an account. The OAuth header must carry xoauth_requestor_id.")]
    RequestorMissing,

    [Description("No account matches the supplied identity.")]
    AccountNotFound,

    [Description("The supplied x_uid is invalid. It must be a decimal account id.")]
    XUidInvalid,

    [Description("The supplied x_uid belongs to another account than the one that signed the request.")]
    XUidNotOwned,

    [Description("The supplied player id is invalid. It must be a decimal user id.")]
    PlayerIdInvalid,

    [Description("No player has the supplied user id. A device enrolls its player with client/id first.")]
    PlayerNotFound,

    [Description("No MasterLottery row matches the supplied lottery id.")]
    LotteryNotFound,

    [Description("The import must name an account number, a uuid and the device's public key.")]
    ImportInvalid,

    [Description("The lottery has reached its draw limit for this player.")]
    LotteryLimitReached,

    [Description("The tutorial lottery cannot grant this character: it is not in the tutorial pool, or a different character was already confirmed.")]
    TutorialLotteryInvalid,

    [Description("The player does not have this character.")]
    CharacterNotFound,

    [Description("The player does not have this piece of equipment.")]
    EquipmentNotFound,

    [Description("This piece of equipment is already at its highest level.")]
    EquipmentLevelAtMaximum,

    [Description("The piece of equipment is locked. Unlock it before selling it.")]
    EquipmentLocked,

    [Description("A character wears this piece of equipment. Take it off before selling it.")]
    EquipmentWorn,

    [Description("An upgrade needs upgrade stones, and at least one of each kind it names.")]
    UpgradeStonesInvalid,

    [Description("The player does not have enough of these items.")]
    ItemsInsufficient,

    [Description("This item cannot be sold.")]
    ItemNotSellable,

    [Description("The player does not have enough lucre.")]
    LucreInsufficient,

    [Description("This panel is not on the character's mana board.")]
    ManaBoardPanelInvalid,

    [Description("The character cannot unlock this panel yet. It needs a higher level or rarity, or the panel before it.")]
    ManaBoardPanelUnavailable,

    [Description("Gems cannot be spent on this server yet.")]
    GemsNotSupported,

    [Description("The server does not have the game data for this. Data built by an older version of Gareth has to be updated.")]
    MasterDataMissing,
}
