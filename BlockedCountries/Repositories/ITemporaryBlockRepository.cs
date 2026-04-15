using BlockedCountries.Models;

namespace BlockedCountries.Repositories;

public interface ITemporaryBlockRepository
{
    Task<bool> AddTemporaryBlockAsync(TemporaryBlock block);
    Task<bool> RemoveTemporaryBlockAsync(string countryCode);
    Task<bool> IsCountryTemporarilyBlockedAsync(string countryCode);
    Task<TemporaryBlock?> GetTemporaryBlockAsync(string countryCode);
    Task<List<TemporaryBlock>> GetAllTemporaryBlocksAsync();
    Task<List<TemporaryBlock>> GetExpiredTemporaryBlocksAsync();
    Task<int> RemoveExpiredBlocksAsync();
}
