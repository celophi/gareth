namespace Gareth.Application.Operations;

public interface IAccountOverviewService
{
    Task<IReadOnlyList<AccountOverview>> ListAsync();

    Task<int> CountAsync();
}
