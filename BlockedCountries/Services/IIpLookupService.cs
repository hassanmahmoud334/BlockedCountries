using BlockedCountries.Models.Dtos;

namespace BlockedCountries.Services;

public interface IIpLookupService
{
    Task<IpLookupResponse?> LookupIpAsync(string ipAddress);
}
