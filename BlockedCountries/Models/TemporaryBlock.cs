namespace BlockedCountries.Models;
public class TemporaryBlock
{
    public required string CountryCode { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
}
