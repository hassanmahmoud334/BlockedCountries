using BlockedCountries.Configuration;
using BlockedCountries.Models.Dtos;
using Newtonsoft.Json;
using Microsoft.Extensions.Options;

namespace BlockedCountries.Services;

public class IpapiGeolocationApiClient : IGeolocationApiClient
{
    private readonly HttpClient _httpClient;
    private readonly GeolocationApiSettings _settings;
    private readonly ILogger<IpapiGeolocationApiClient> _logger;

    public IpapiGeolocationApiClient(
        HttpClient httpClient,
        IOptions<GeolocationApiSettings> settings,
        ILogger<IpapiGeolocationApiClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpClient.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    }

    public async Task<IpLookupResponse?> LookupIpWithRetryAsync(string ipAddress)
    {
        int retryCount = 0;
        while (retryCount < _settings.MaxRetries)
        {
            try
            {
                var endpoint = $"{_settings.BaseUrl}/{ipAddress}/json?key={_settings.ApiKey}";
                var response = await _httpClient.GetAsync(endpoint);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var result = ParseIpapiResponse(content);

                    if (result != null)
                    {
                        _logger.LogInformation("Successfully looked up IP {IpAddress}: {CountryCode}", ipAddress, result.CountryCode);
                        return result;
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                         response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    _logger.LogWarning("IP lookup failed for {IpAddress}: {StatusCode}", ipAddress, response.StatusCode);
                    return null;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    _logger.LogWarning("Rate limit exceeded from geolocation API");
                    throw new InvalidOperationException("API rate limit exceeded");
                }
            }
            catch (HttpRequestException ex) when (_settings.EnableRetry && retryCount < _settings.MaxRetries - 1)
            {
                retryCount++;
                _logger.LogWarning(ex, "HTTP error during IP lookup (attempt {Attempt}/{MaxRetries})", retryCount, _settings.MaxRetries);
                await Task.Delay(1000 * retryCount);
            }
            catch (TaskCanceledException ex) when (_settings.EnableRetry && retryCount < _settings.MaxRetries - 1)
            {
                retryCount++;
                _logger.LogWarning(ex, "Timeout during IP lookup (attempt {Attempt}/{MaxRetries})", retryCount, _settings.MaxRetries);
                await Task.Delay(1000 * retryCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during IP lookup");
                throw;
            }
        }

        return null;
    }

    private IpLookupResponse? ParseIpapiResponse(string json)
    {
        try
        {
            var data = JsonConvert.DeserializeObject<dynamic>(json);

            if (data == null)
                return null;

            // Check for error in response
            if (data["error"] != null && data["error"].Value == true)
            {
                var errorReason = data["reason"]?.Value as string ?? "Unknown";
                _logger.LogWarning("API returned error: {ErrorReason}", errorReason);
                return null;
            }

            var countryCode = data["country_code"]?.Value as string;
            var countryName = data["country_name"]?.Value as string;
            var ipAddress = data["ip"]?.Value as string;

            if (string.IsNullOrEmpty(countryCode) || string.IsNullOrEmpty(countryName) || string.IsNullOrEmpty(ipAddress))
            {
                _logger.LogWarning("Incomplete data in response from geolocation API");
                return null;
            }

            return new IpLookupResponse
            {
                IpAddress = ipAddress,
                CountryCode = countryCode,
                CountryName = countryName,
                City = data["city"]?.Value as string,
                ISP = data["org"]?.Value as string ?? data["isp"]?.Value as string,
                Timezone = data["timezone"]?.Value as string
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing geolocation API response");
            return null;
        }
    }
}
