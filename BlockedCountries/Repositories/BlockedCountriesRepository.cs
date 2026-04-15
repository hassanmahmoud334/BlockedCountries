using BlockedCountries.Models;
using System.Collections.Concurrent;

namespace BlockedCountries.Repositories;

public class BlockedCountriesRepository : IBlockedCountriesRepository
{
    private readonly ConcurrentDictionary<string, BlockedCountry> _blockedCountries;

    public BlockedCountriesRepository()
    {
        _blockedCountries = new ConcurrentDictionary<string, BlockedCountry>(StringComparer.OrdinalIgnoreCase);
    }

    public Task<bool> AddBlockedCountryAsync(BlockedCountry country)
    {
        var result = _blockedCountries.TryAdd(country.CountryCode.ToUpper(), country);
        return Task.FromResult(result);
    }

    public Task<bool> RemoveBlockedCountryAsync(string countryCode)
    {
        var result = _blockedCountries.TryRemove(countryCode.ToUpper(), out _);
        return Task.FromResult(result);
    }

    public Task<bool> IsCountryBlockedAsync(string countryCode)
    {
        var result = _blockedCountries.ContainsKey(countryCode.ToUpper());
        return Task.FromResult(result);
    }

    public Task<BlockedCountry?> GetBlockedCountryAsync(string countryCode)
    {
        _blockedCountries.TryGetValue(countryCode.ToUpper(), out var country);
        return Task.FromResult(country);
    }

    public Task<List<BlockedCountry>> GetAllBlockedCountriesAsync()
    {
        var countries = _blockedCountries.Values.ToList();
        return Task.FromResult(countries);
    }

    public Task<List<BlockedCountry>> SearchBlockedCountriesAsync(string searchTerm)
    {
        var results = _blockedCountries.Values
            .Where(c => c.CountryCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                       c.CountryName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(results);
    }
}
