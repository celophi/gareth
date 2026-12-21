namespace Gareth.Api.Tests.TestModels;

public sealed record TestLinkLevelViewModel(long MasterIdentityId, int Exp, int Level, int ReceivedLevel, bool IsConfirmed);
