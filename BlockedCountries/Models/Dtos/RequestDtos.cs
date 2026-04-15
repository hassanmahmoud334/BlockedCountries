namespace BlockedCountries.Models.Dtos;
public class BlockCountryRequest
{
    public required string CountryCode { get; set; }
    public string? CountryName { get; set; }
}
public class TemporalBlockRequest
{
    public required string CountryCode { get; set; }
    public int DurationMinutes { get; set; }
}
