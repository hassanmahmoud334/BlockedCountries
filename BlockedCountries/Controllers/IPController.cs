using BlockedCountries.Models;
using BlockedCountries.Models.Dtos;
using BlockedCountries.Repositories;
using BlockedCountries.Services;
using BlockedCountries.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace BlockedCountries.Controllers;

[ApiController]
[Route("api/ip")]
[Produces("application/json")]
public class IPController : ControllerBase
{
    private readonly IGeolocationService _geolocationService;
    private readonly IBlockedCountriesRepository _blockedCountriesRepository;
    private readonly ITemporaryBlockRepository _temporaryBlockRepository;
    private readonly IBlockedAttemptLogRepository _blockedAttemptLogRepository;
    private readonly ILogger<IPController> _logger;

    public IPController(
        IGeolocationService geolocationService,
        IBlockedCountriesRepository blockedCountriesRepository,
        ITemporaryBlockRepository temporaryBlockRepository,
        IBlockedAttemptLogRepository blockedAttemptLogRepository,
        ILogger<IPController> logger)
    {
        _geolocationService = geolocationService;
        _blockedCountriesRepository = blockedCountriesRepository;
        _temporaryBlockRepository = temporaryBlockRepository;
        _blockedAttemptLogRepository = blockedAttemptLogRepository;
        _logger = logger;
    }

    [HttpGet("lookup")]
    [ProducesResponseType(typeof(IpLookupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IpLookupResponse>> LookupIp([FromQuery] string? ipAddress)
    {
        string? targetIp = ipAddress;

        if (string.IsNullOrWhiteSpace(targetIp))
        {
            targetIp = IpHelper.GetCallerIpAddress(HttpContext);

            if (string.IsNullOrWhiteSpace(targetIp))
            {
                _logger.LogWarning("Could not determine caller's IP address");
                return BadRequest(new { error = "Could not determine your IP address. Please provide an ipAddress parameter." });
            }

            _logger.LogInformation("Using caller's IP for lookup: {IpAddress}", targetIp);
        }
        else
        {
            targetIp = targetIp.Trim();
        }

        // Validate IP format
        if (!IpHelper.IsValidIpAddress(targetIp))
        {
            _logger.LogWarning("Invalid IP address format: {IpAddress}", targetIp);
            return BadRequest(new { error = $"Invalid IP address format: {targetIp}. Please provide a valid IPv4 or IPv6 address." });
        }

        // Perform geolocation lookup
        var geoResult = await _geolocationService.LookupIpAsync(targetIp);

        if (geoResult == null)
        {
            _logger.LogWarning("Geolocation lookup failed for IP: {IpAddress}", targetIp);
            return NotFound(new { error = $"Could not find geolocation information for IP: {targetIp}" });
        }

        _logger.LogInformation("Successfully looked up IP {IpAddress}: {CountryCode}", targetIp, geoResult.CountryCode);

        return Ok(geoResult);
    }

    [HttpGet("check-block")]
    [ProducesResponseType(typeof(IpBlockCheckResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IpBlockCheckResponse>> CheckIfBlocked()
    {
        // Step 1: Get caller's IP address
        var callerIp = IpHelper.GetCallerIpAddress(HttpContext);

        if (string.IsNullOrWhiteSpace(callerIp))
        {
            _logger.LogWarning("Could not determine caller's IP address for block check");
            return BadRequest(new { error = "Could not determine your IP address" });
        }

        _logger.LogInformation("Checking if IP is blocked: {IpAddress}", callerIp);

        var geoResult = await _geolocationService.LookupIpAsync(callerIp);

        if (geoResult == null)
        {
            _logger.LogWarning("Geolocation lookup failed for block check: {IpAddress}", callerIp);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, 
                new { error = "Could not fetch geolocation information. Please try again later." });
        }

        // Step 3: Check if country is in blocked list (permanent block)
        var isPermanentlyBlocked = await _blockedCountriesRepository.IsCountryBlockedAsync(geoResult.CountryCode);

        // Step 4: Check if country has temporary block
        var isTemporarilyBlocked = await _temporaryBlockRepository.IsCountryTemporarilyBlockedAsync(geoResult.CountryCode);

        var isBlocked = isPermanentlyBlocked || isTemporarilyBlocked;

        // Step 5: Log the attempt
        var userAgent = HttpContext.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
        var logEntry = new BlockedAttemptLog
        {
            IpAddress = callerIp,
            CountryCode = geoResult.CountryCode,
            IsBlocked = isBlocked,
            UserAgent = userAgent,
            Timestamp = DateTime.UtcNow
        };

        await _blockedAttemptLogRepository.AddLogAsync(logEntry);

        var status = isBlocked ? "BLOCKED" : "ALLOWED";
        _logger.LogInformation(
            "IP block check completed - IP: {IpAddress}, Country: {CountryCode}, Status: {Status}",
            callerIp, geoResult.CountryCode, status);

        var response = new IpBlockCheckResponse
        {
            IpAddress = callerIp,
            CountryCode = geoResult.CountryCode,
            IsBlocked = isBlocked,
            Status = isBlocked 
                ? (isPermanentlyBlocked ? "PERMANENTLY_BLOCKED" : "TEMPORARILY_BLOCKED")
                : "ALLOWED"
        };

        return Ok(response);
    }
}
