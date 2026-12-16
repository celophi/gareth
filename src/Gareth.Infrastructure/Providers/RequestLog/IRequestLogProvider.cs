namespace Gareth.Infrastructure.Providers.RequestLog;

internal interface IRequestLogProvider
{
    Task AppendAsync(RequestLogDataModel entry);

    Task<List<RequestLogDataModel>> ListNewestFirstAsync(int count);
}
