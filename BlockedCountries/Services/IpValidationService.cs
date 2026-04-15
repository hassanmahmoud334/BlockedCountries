using BlockedCountries.Utilities;

namespace BlockedCountries.Services;

public class IpValidationService : IIpValidationService
{
    private readonly ILogger<IpValidationService> _logger;

    public IpValidationService(ILogger<IpValidationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> IsValidPublicIpAsync(string ipAddress)
    {
        if (!IpHelper.IsValidIpAddress(ipAddress))
        {
            _logger.LogWarning("Invalid IP address format: {IpAddress}", ipAddress);
            return false;
        }

        if (IsPrivateIp(ipAddress))
        {
            _logger.LogWarning("Attempt to lookup private IP address: {IpAddress}", ipAddress);
            return false;
        }

        return await Task.FromResult(true);
    }

    public bool IsPrivateIp(string ipAddress)
    {
        return ipAddress switch
        {
            var ip when ip.StartsWith("10.") => true,
            var ip when ip.StartsWith("172.16.") || ip.StartsWith("172.17.") || 
                       ip.StartsWith("172.18.") || ip.StartsWith("172.19.") ||
                       ip.StartsWith("172.20.") || ip.StartsWith("172.21.") ||
                       ip.StartsWith("172.22.") || ip.StartsWith("172.23.") ||
                       ip.StartsWith("172.24.") || ip.StartsWith("172.25.") ||
                       ip.StartsWith("172.26.") || ip.StartsWith("172.27.") ||
                       ip.StartsWith("172.28.") || ip.StartsWith("172.29.") ||
                       ip.StartsWith("172.30.") || ip.StartsWith("172.31.") => true,
            var ip when ip.StartsWith("192.168.") => true,
            var ip when ip.StartsWith("127.") => true,
            var ip when ip == "::1" => true,
            var ip when ip.StartsWith("fc") || ip.StartsWith("fd") => true,
            _ => false
        };
    }
}
