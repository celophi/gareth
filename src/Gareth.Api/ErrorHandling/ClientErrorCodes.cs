using System.Collections.Frozen;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.ErrorHandling;

public static class ClientErrorCodes
{
    public const int Common = 1000001;
    public const int ApiLock = 1000005;
    public const int UserDataNotFound = 5000001;
    public const int GemIsNotEnough = 10000011;
    public const int StaminaIsNotEnough = 10000012;
    public const int ItemIsNotEnough = 10000013;
    public const int PointIsNotEnough = 10000014;
    public const int StaminaRecoverInvalid = 10000031;
    public const int MultiJoinNotFound = 11010001;
    public const int MultiJoinNotOpen = 11010002;
    public const int MultiJoinKicked = 11010003;
    public const int MultiRoomNotFound = 11010004;
    public const int MultiJoinNotEmpty = 11010005;
    public const int MultiJoinNotCleared = 11010006;
    public const int ExpiredEventStart = 11020001;
    public const int ReportAlreadyExist = 11020003;
    public const int PartyIsInvalid = 12000001;
    public const int WeaponCanNotEquip = 12000005;
    public const int CharacterRefine = 13000001;
    public const int CharacterEvolve = 13000101;
    public const int CharacterLimitBreak = 13000201;
    public const int CharacterAwake = 13000301;
    public const int ManaBoardRefine = 13001001;
    public const int MemoryGemRefine = 14000001;
    public const int MemoryGemLimitBreak = 14000101;
    public const int EquipmentRefine = 15000001;
    public const int MultiRoomCanNotOpen = 16000001;
    public const int MultiRoomUpdate = 16000002;
    public const int Lottery = 17000001;
    public const int Mission = 18000001;
    public const int Exchange = 19000001;
    public const int UserNotFound = 20000001;
    public const int FriendApplicationNotFound = 20000002;
    public const int FriendApplicationDuplicated = 20000003;
    public const int FriendMaxSelf = 20000005;
    public const int FriendApplicationMaxSelf = 20000006;
    public const int FriendApplicationMaxTarget = 20000007;
    public const int FriendMaxTarget = 20000008;
    public const int GiftDoesNotExists = 21000001;
    public const int CodeNotExists = 22000001;
    public const int Abyss = 24000001;
    public const int InviteInvalid = 25000001;
    public const int InviteNotFound = 25000002;
    public const int InviteUser = 25000003;
    public const int InviteAlreadyRegister = 25000004;
    public const int TitleBack = 8000001;
    public const int MasterDataNotFound = 99000002;

    private static readonly FrozenDictionary<GameErrorType, int> Codes = new Dictionary<GameErrorType, int>
    {
        [GameErrorType.PlayerChangedConcurrently] = ApiLock,
        [GameErrorType.PlayerNotFound] = UserDataNotFound,
        [GameErrorType.MasterDataMissing] = MasterDataNotFound,
        [GameErrorType.GemsInsufficient] = GemIsNotEnough,
        [GameErrorType.StaminaInsufficient] = StaminaIsNotEnough,
        [GameErrorType.ItemsInsufficient] = ItemIsNotEnough,
        [GameErrorType.PointsInsufficient] = PointIsNotEnough,
        [GameErrorType.LucreInsufficient] = PointIsNotEnough,
        [GameErrorType.StaminaRecoveryInvalid] = StaminaRecoverInvalid,
        [GameErrorType.EventClosed] = ExpiredEventStart,
        [GameErrorType.EpisodeNoTriesLeft] = ItemIsNotEnough,
        [GameErrorType.RankingReportRepeated] = ReportAlreadyExist,
        [GameErrorType.PartyNotFound] = PartyIsInvalid,
        [GameErrorType.CharacterWeaponInvalid] = WeaponCanNotEquip,
        [GameErrorType.CharacterRefineInvalid] = CharacterRefine,
        [GameErrorType.CharacterStatusLimitReached] = CharacterRefine,
        [GameErrorType.CharacterEvolveUnavailable] = CharacterEvolve,
        [GameErrorType.CharacterLimitBreakAtMaximum] = CharacterLimitBreak,
        [GameErrorType.CharacterAwakeUnavailable] = CharacterAwake,
        [GameErrorType.ManaBoardPanelInvalid] = ManaBoardRefine,
        [GameErrorType.ManaBoardPanelUnavailable] = ManaBoardRefine,
        [GameErrorType.MemoryGemLevelAtMaximum] = MemoryGemRefine,
        [GameErrorType.MemoryGemExpItemsInvalid] = MemoryGemRefine,
        [GameErrorType.MemoryGemMaterialsInvalid] = MemoryGemLimitBreak,
        [GameErrorType.MemoryGemLimitBreakAtMaximum] = MemoryGemLimitBreak,
        [GameErrorType.EquipmentLevelAtMaximum] = EquipmentRefine,
        [GameErrorType.UpgradeStonesInvalid] = EquipmentRefine,
        [GameErrorType.LotteryNotFound] = Lottery,
        [GameErrorType.LotteryLimitReached] = Lottery,
        [GameErrorType.BingoSheetNotFound] = Mission,
        [GameErrorType.ExchangeInvalid] = Exchange,
        [GameErrorType.ExchangeLimitReached] = Exchange,
        [GameErrorType.ExchangeLocked] = Exchange,
        [GameErrorType.GiftNotFound] = GiftDoesNotExists,
        [GameErrorType.AbyssNotFound] = Abyss,
        [GameErrorType.AbyssNoChallengeLeft] = Abyss,
        [GameErrorType.AbyssRecoveryLimit] = Abyss,
        [GameErrorType.GameDateChanged] = TitleBack,
        [GameErrorType.ProfileNotFound] = UserNotFound,
        [GameErrorType.FriendPlayerNotFound] = UserNotFound,
        [GameErrorType.FriendApplicationNotFound] = FriendApplicationNotFound,
        [GameErrorType.FriendApplicationDuplicated] = FriendApplicationDuplicated,
        [GameErrorType.FriendListFull] = FriendMaxSelf,
        [GameErrorType.FriendApplicationsFull] = FriendApplicationMaxSelf,
        [GameErrorType.FriendTargetApplicationsFull] = FriendApplicationMaxTarget,
        [GameErrorType.FriendTargetListFull] = FriendMaxTarget,
        [GameErrorType.SerialCodeNotFound] = CodeNotExists,
        [GameErrorType.CoopUnavailable] = MultiRoomCanNotOpen,
        [GameErrorType.CoopRoomNotFound] = MultiJoinNotFound,
        [GameErrorType.CoopRoomNotOpen] = MultiJoinNotOpen,
        [GameErrorType.CoopRoomKicked] = MultiJoinKicked,
        [GameErrorType.CoopRoomGone] = MultiRoomNotFound,
        [GameErrorType.CoopRoomFull] = MultiJoinNotEmpty,
        [GameErrorType.CoopRoomNeedsClear] = MultiJoinNotCleared,
        [GameErrorType.CoopRoomNotHost] = MultiRoomUpdate,
        [GameErrorType.InviteClosed] = InviteInvalid,
        [GameErrorType.InviteCodeNotFound] = InviteNotFound,
        [GameErrorType.InviteOwnCode] = InviteUser,
        [GameErrorType.InviteAlreadyEntered] = InviteAlreadyRegister,
    }.ToFrozenDictionary();

    private static readonly FrozenSet<GameErrorType> NotGameRequests = new HashSet<GameErrorType>
    {
        GameErrorType.DevicePublicKeyMissing,
        GameErrorType.DevicePublicKeyInvalid,
        GameErrorType.SignatureInvalid,
        GameErrorType.RequestExpired,
        GameErrorType.RequestRepeated,
        GameErrorType.RequestorMissing,
        GameErrorType.AccountNotFound,
        GameErrorType.XUidInvalid,
        GameErrorType.XUidNotOwned,
    }.ToFrozenSet();

    public static int? CodeOf(GameErrorType errorType) =>
        NotGameRequests.Contains(errorType) ? null : Codes.GetValueOrDefault(errorType, Common);
}
