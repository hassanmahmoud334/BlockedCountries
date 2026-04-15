namespace BlockedCountries.Models;
public class BlockedCountry
{
    public required string CountryCode { get; set; }
    public required string CountryName { get; set; }
    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;
}