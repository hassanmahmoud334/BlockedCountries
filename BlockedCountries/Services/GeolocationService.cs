using BlockedCountries.Models.Dtos;

namespace BlockedCountries.Services;

public class GeolocationService : IIpLookupService
{
    private readonly IGeolocationApiClient _apiClient;
    private readonly IIpValidationService _validationService;
    private readonly ILogger<GeolocationService> _logger;

    public GeolocationService(
        IGeolocationApiClient apiClient,
        IIpValidationService validationService,
        ILogger<GeolocationService> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IpLookupResponse?> LookupIpAsync(string ipAddress)
    {
        try
        {
            var isValid = await _validationService.IsValidPublicIpAsync(ipAddress);
            if (!isValid)
            {
                return null;
            }

            var response = await _apiClient.LookupIpWithRetryAsync(ipAddress);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error looking up IP address: {IpAddress}", ipAddress);
            return null;
        }
    }
}
