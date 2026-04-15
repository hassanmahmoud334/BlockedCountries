using System.Net;

namespace BlockedCountries.Utilities;

public static class IpHelper
{
    public static bool IsValidIpAddress(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
            return false;

        return IPAddress.TryParse(ip, out _);
    }

    public static string? GetCallerIpAddress(HttpContext httpContext)
    {
        if (httpContext == null)
            return null;

        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var ips = forwardedFor.Split(',');
            var ip = ips[0].Trim();
            if (IsValidIpAddress(ip))
                return ip;
        }

        var realIp = httpContext.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp) && IsValidIpAddress(realIp))
            return realIp;

        var cfIp = httpContext.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(cfIp) && IsValidIpAddress(cfIp))
            return cfIp;

        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();
        if (!string.IsNullOrEmpty(remoteIp) && IsValidIpAddress(remoteIp))
        {
            if (remoteIp != "::1" && remoteIp != "127.0.0.1")
                return remoteIp;
        }

        return null;
    }
}
