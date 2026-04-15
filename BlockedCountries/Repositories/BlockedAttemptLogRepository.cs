using BlockedCountries.Models;

namespace BlockedCountries.Repositories;

public class BlockedAttemptLogRepository : IBlockedAttemptLogRepository
{
    private readonly List<BlockedAttemptLog> _logs = new();
    private readonly object _lockObject = new();

    public Task AddLogAsync(BlockedAttemptLog log)
    {
        lock (_lockObject)
        {
            _logs.Add(log);
        }
        return Task.CompletedTask;
    }

    public Task<(List<BlockedAttemptLog>, int)> GetLogsAsync(int page, int pageSize)
    {
        lock (_lockObject)
        {
            var totalCount = _logs.Count;
            var items = _logs
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            return Task.FromResult((items, totalCount));
        }
    }

    public Task<List<BlockedAttemptLog>> GetLogsByIpAsync(string ipAddress)
    {
        lock (_lockObject)
        {
            var items = _logs
                .Where(l => l.IpAddress == ipAddress)
                .OrderByDescending(l => l.Timestamp)
                .ToList();
            return Task.FromResult(items);
        }
    }

    public Task<List<BlockedAttemptLog>> GetLogsByCountryAsync(string countryCode)
    {
        lock (_lockObject)
        {
            var items = _logs
                .Where(l => l.CountryCode.Equals(countryCode, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(l => l.Timestamp)
                .ToList();
            return Task.FromResult(items);
        }
    }

    public Task<(List<BlockedAttemptLog>, int)> GetBlockedLogsAsync(int page, int pageSize)
    {
        lock (_lockObject)
        {
            var filtered = _logs.Where(l => l.IsBlocked).ToList();
            var totalCount = filtered.Count;
            var items = filtered
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            return Task.FromResult((items, totalCount));
        }
    }

    public Task ClearLogsAsync()
    {
        lock (_lockObject)
        {
            _logs.Clear();
        }
        return Task.CompletedTask;
    }
}
