using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Saving;

internal static class SaveTries
{
    public const int Most = 3;

    public static async Task<T> RepeatAsync<T>(string what, Func<Task<(T Result, bool IsSaved)>> loadChangeAndSave, int most = Most)
    {
        for (var tries = 1; tries <= most; tries++)
        {
            var (result, isSaved) = await loadChangeAndSave();
            if (isSaved)
            {
                return result;
            }
        }

        throw new GameException(GameErrorType.ChangedConcurrently, $"{what} was saved by another request {most} times in a row.");
    }
}
