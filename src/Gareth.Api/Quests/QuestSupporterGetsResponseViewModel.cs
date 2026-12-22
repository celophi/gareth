namespace Gareth.Api.Quests;

public sealed record QuestSupporterGetsResponseViewModel(int Code, IReadOnlyList<QuestFriendSupporterStructViewModel> Supporters);
