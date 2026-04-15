using BlockedCountries.Models;
using BlockedCountries.Repositories.Utilities;
using System.Collections.Concurrent;

namespace BlockedCountries.Repositories;

public class TemporaryBlockRepository : ITemporaryBlockRepository
{
    private readonly ConcurrentDictionary<string, TemporaryBlock> _temporaryBlocks;
    private readonly IExpirationService _expirationService;

    public TemporaryBlockRepository(IExpirationService expirationService)
    {
        _temporaryBlocks = new ConcurrentDictionary<string, TemporaryBlock>(StringComparer.OrdinalIgnoreCase);
        _expirationService = expirationService ?? throw new ArgumentNullException(nameof(expirationService));
    }

    public Task<bool> AddTemporaryBlockAsync(TemporaryBlock block)
    {
        var result = _temporaryBlocks.TryAdd(block.CountryCode.ToUpper(), block);
        return Task.FromResult(result);
    }

    public Task<bool> RemoveTemporaryBlockAsync(string countryCode)
    {
        var result = _temporaryBlocks.TryRemove(countryCode.ToUpper(), out _);
        return Task.FromResult(result);
    }

    public Task<bool> IsCountryTemporarilyBlockedAsync(string countryCode)
    {
        if (_temporaryBlocks.TryGetValue(countryCode.ToUpper(), out var block))
        {
            if (_expirationService.IsExpired(block))
            {
                _temporaryBlocks.TryRemove(countryCode.ToUpper(), out _);
                return Task.FromResult(false);
            }
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<TemporaryBlock?> GetTemporaryBlockAsync(string countryCode)
    {
        if (_temporaryBlocks.TryGetValue(countryCode.ToUpper(), out var block))
        {
            if (_expirationService.IsExpired(block))
            {
                _temporaryBlocks.TryRemove(countryCode.ToUpper(), out _);
                return Task.FromResult<TemporaryBlock?>(null);
            }
            return Task.FromResult<TemporaryBlock?>(block);
        }
        return Task.FromResult<TemporaryBlock?>(null);
    }

    public Task<List<TemporaryBlock>> GetAllTemporaryBlocksAsync()
    {
        var blocks = _temporaryBlocks.Values
            .Where(b => !_expirationService.IsExpired(b))
            .ToList();
        return Task.FromResult(blocks);
    }

    public Task<List<TemporaryBlock>> GetExpiredTemporaryBlocksAsync()
    {
        var expired = _temporaryBlocks.Values
            .Where(b => _expirationService.IsExpired(b))
            .ToList();
        return Task.FromResult(expired);
    }

    public async Task<int> RemoveExpiredBlocksAsync()
    {
        var expired = await GetExpiredTemporaryBlocksAsync();
        int removed = 0;
        foreach (var block in expired)
        {
            if (_temporaryBlocks.TryRemove(block.CountryCode.ToUpper(), out _))
            {
                removed++;
            }
        }
        return removed;
    }
}
