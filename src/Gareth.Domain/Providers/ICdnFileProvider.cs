namespace Gareth.Domain.Providers;

public interface ICdnFileProvider
{
    CdnFile? Find(string relativePath);
}
