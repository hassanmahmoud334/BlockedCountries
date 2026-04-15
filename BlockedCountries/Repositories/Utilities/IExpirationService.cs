using BlockedCountries.Models;

namespace BlockedCountries.Repositories.Utilities;

public interface IExpirationService
{
    bool IsExpired(TemporaryBlock block);
}

public class TemporaryBlockExpirationService : IExpirationService
{
    public bool IsExpired(TemporaryBlock block)
    {
        return DateTime.UtcNow >= block.ExpiresAt;
    }
}
