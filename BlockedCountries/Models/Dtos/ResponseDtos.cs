namespace BlockedCountries.Models.Dtos;
public abstract class BaseResponse
{
    public required string Message { get; set; }
}

public class BlockCountryResponse : BaseResponse
{
    public required string CountryCode { get; set; }
    public required string CountryName { get; set; }
}

public class IpLookupResponse
{
    public required string IpAddress { get; set; }
    public required string CountryCode { get; set; }
    public required string CountryName { get; set; }
    public string? City { get; set; }
    public string? ISP { get; set; }
    public string? Timezone { get; set; }
}

public class IpBlockCheckResponse
{
    public required string IpAddress { get; set; }
    public required string CountryCode { get; set; }
    public bool IsBlocked { get; set; }
    public required string Status { get; set; }
}
