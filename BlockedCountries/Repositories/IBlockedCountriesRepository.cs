using BlockedCountries.Models;

namespace BlockedCountries.Repositories;

public interface IBlockedCountriesRepository
{
    Task<bool> AddBlockedCountryAsync(BlockedCountry country);
    Task<bool> RemoveBlockedCountryAsync(string countryCode);
    Task<bool> IsCountryBlockedAsync(string countryCode);
    Task<BlockedCountry?> GetBlockedCountryAsync(string countryCode);
    Task<List<BlockedCountry>> GetAllBlockedCountriesAsync();
    Task<List<BlockedCountry>> SearchBlockedCountriesAsync(string searchTerm);
}
