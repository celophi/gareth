namespace Gareth.Domain.Operations;

public interface IAccountOverviewService
{
    Task<IReadOnlyList<AccountOverview>> ListAsync();

    Task<int> CountAsync();
}
