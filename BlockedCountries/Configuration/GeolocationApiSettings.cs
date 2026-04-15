namespace BlockedCountries.Configuration;

public class GeolocationApiSettings
{
    public string Provider { get; set; } = "ipapi";
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://ipapi.co";
    public int TimeoutSeconds { get; set; } = 10;
    public bool EnableRetry { get; set; } = true;
    public int MaxRetries { get; set; } = 3;
}
