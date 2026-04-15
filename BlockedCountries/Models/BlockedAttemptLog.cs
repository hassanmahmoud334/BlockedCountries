namespace BlockedCountries.Models;
public class BlockedAttemptLog
{
    public required string IpAddress { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public required string CountryCode { get; set; }
    public bool IsBlocked { get; set; }
    public string? UserAgent { get; set; }
}