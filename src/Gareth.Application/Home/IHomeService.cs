using Gareth.Domain.Players;

namespace Gareth.Application.Home;

public interface IHomeService
{
    Task<HomeOverview> VisitAsync(UserId userId);
}
