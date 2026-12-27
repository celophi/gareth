namespace Gareth.Application.Operations;

public interface IServerOverviewService
{
    Task<ServerOverview> GetAsync();
}
