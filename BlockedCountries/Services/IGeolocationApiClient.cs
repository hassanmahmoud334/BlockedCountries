using BlockedCountries.Models.Dtos;

namespace BlockedCountries.Services;

public interface IGeolocationApiClient
{
    Task<IpLookupResponse?> LookupIpWithRetryAsync(string ipAddress);
}
