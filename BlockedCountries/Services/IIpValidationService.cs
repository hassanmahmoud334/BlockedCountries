namespace BlockedCountries.Services;

public interface IIpValidationService
{
    Task<bool> IsValidPublicIpAsync(string ipAddress);
    bool IsPrivateIp(string ipAddress);
}
