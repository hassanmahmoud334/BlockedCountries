using BlockedCountries.Models;

namespace BlockedCountries.Repositories;

public interface IBlockedAttemptLogRepository
{
    Task AddLogAsync(BlockedAttemptLog log);
    Task<(List<BlockedAttemptLog> Items, int TotalCount)> GetLogsAsync(int page, int pageSize);
    Task<List<BlockedAttemptLog>> GetLogsByIpAsync(string ipAddress);
    Task<List<BlockedAttemptLog>> GetLogsByCountryAsync(string countryCode);
    Task<(List<BlockedAttemptLog> Items, int TotalCount)> GetBlockedLogsAsync(int page, int pageSize);
    Task ClearLogsAsync();
}
