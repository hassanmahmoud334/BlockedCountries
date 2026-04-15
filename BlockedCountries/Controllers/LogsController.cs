using BlockedCountries.Models;
using BlockedCountries.Models.Dtos;
using BlockedCountries.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BlockedCountries.Controllers;

[ApiController]
[Route("api/logs")]
[Produces("application/json")]
public class LogsController : ControllerBase
{
    private readonly IBlockedAttemptLogRepository _blockedAttemptLogRepository;
    private readonly ILogger<LogsController> _logger;

    public LogsController(
        IBlockedAttemptLogRepository blockedAttemptLogRepository,
        ILogger<LogsController> logger)
    {
        _blockedAttemptLogRepository = blockedAttemptLogRepository;
        _logger = logger;
    }

    [HttpGet("blocked-attempts")]
    [ProducesResponseType(typeof(PaginatedResponse<BlockedAttemptLog>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResponse<BlockedAttemptLog>>> GetBlockedAttempts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1)
        {
            _logger.LogWarning("GetBlockedAttempts called with invalid page: {Page}", page);
            return BadRequest(new { error = "Page number must be greater than 0" });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            _logger.LogWarning("GetBlockedAttempts called with invalid pageSize: {PageSize}", pageSize);
            return BadRequest(new { error = "Page size must be between 1 and 100" });
        }

        // Get logs from repository with pagination
        var (items, totalCount) = await _blockedAttemptLogRepository.GetLogsAsync(page, pageSize);

        _logger.LogInformation(
            "Retrieved blocked attempt logs - Page: {Page}, PageSize: {PageSize}, Total: {Total}",
            page, pageSize, totalCount);

        var response = new PaginatedResponse<BlockedAttemptLog>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return Ok(response);
    }

    [HttpGet("blocked-attempts/blocked-only")]
    [ProducesResponseType(typeof(PaginatedResponse<BlockedAttemptLog>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResponse<BlockedAttemptLog>>> GetOnlyBlockedAttempts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        // Validate pagination parameters
        if (page < 1)
        {
            _logger.LogWarning("GetOnlyBlockedAttempts called with invalid page: {Page}", page);
            return BadRequest(new { error = "Page number must be greater than 0" });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            _logger.LogWarning("GetOnlyBlockedAttempts called with invalid pageSize: {PageSize}", pageSize);
            return BadRequest(new { error = "Page size must be between 1 and 100" });
        }

        // Get only blocked logs from repository
        var (items, totalCount) = await _blockedAttemptLogRepository.GetBlockedLogsAsync(page, pageSize);

        _logger.LogInformation(
            "Retrieved blocked-only logs - Page: {Page}, PageSize: {PageSize}, Total: {Total}",
            page, pageSize, totalCount);

        var response = new PaginatedResponse<BlockedAttemptLog>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return Ok(response);
    }

    [HttpGet("blocked-attempts/ip/{ipAddress}")]
    [ProducesResponseType(typeof(List<BlockedAttemptLog>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BlockedAttemptLog>>> GetLogsByIp(string ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            _logger.LogWarning("GetLogsByIp called with empty IP address");
            return BadRequest(new { error = "IP address is required" });
        }

        var logs = await _blockedAttemptLogRepository.GetLogsByIpAsync(ipAddress.Trim());

        if (logs.Count == 0)
        {
            _logger.LogInformation("No logs found for IP: {IpAddress}", ipAddress);
            return NotFound(new { error = $"No logs found for IP: {ipAddress}" });
        }

        _logger.LogInformation("Retrieved {Count} logs for IP: {IpAddress}", logs.Count, ipAddress);

        return Ok(logs);
    }

    [HttpGet("blocked-attempts/country/{countryCode}")]
    [ProducesResponseType(typeof(List<BlockedAttemptLog>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BlockedAttemptLog>>> GetLogsByCountry(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            _logger.LogWarning("GetLogsByCountry called with empty country code");
            return BadRequest(new { error = "Country code is required" });
        }

        countryCode = countryCode.Trim().ToUpper();

        // Validate country code format
        if (countryCode.Length != 2 || !countryCode.All(char.IsLetter))
        {
            _logger.LogWarning("GetLogsByCountry called with invalid country code: {CountryCode}", countryCode);
            return BadRequest(new { error = "Country code must be a 2-letter ISO code" });
        }

        var logs = await _blockedAttemptLogRepository.GetLogsByCountryAsync(countryCode);

        if (logs.Count == 0)
        {
            _logger.LogInformation("No logs found for country: {CountryCode}", countryCode);
            return NotFound(new { error = $"No logs found for country: {countryCode}" });
        }

        _logger.LogInformation("Retrieved {Count} logs for country: {CountryCode}", logs.Count, countryCode);

        return Ok(logs);
    }

    [HttpGet("statistics")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> GetStatistics()
    {
        var (allLogs, _) = await _blockedAttemptLogRepository.GetLogsAsync(1, int.MaxValue);

        var blockedCount = allLogs.Count(l => l.IsBlocked);
        var allowedCount = allLogs.Count(l => !l.IsBlocked);
        var uniqueIps = allLogs.Select(l => l.IpAddress).Distinct().Count();
        var uniqueCountries = allLogs.Select(l => l.CountryCode).Distinct().Count();

        var statistics = new
        {
            TotalAttempts = allLogs.Count,
            BlockedAttempts = blockedCount,
            AllowedAttempts = allowedCount,
            BlockedPercentage = allLogs.Count > 0 ? Math.Round((double)blockedCount / allLogs.Count * 100, 2) : 0,
            UniqueIpAddresses = uniqueIps,
            UniqueCountries = uniqueCountries,
            FirstLogTime = allLogs.OrderBy(l => l.Timestamp).FirstOrDefault()?.Timestamp,
            LastLogTime = allLogs.OrderByDescending(l => l.Timestamp).FirstOrDefault()?.Timestamp
        };

        _logger.LogInformation("Generated statistics - Total: {Total}, Blocked: {Blocked}", 
            allLogs.Count, blockedCount);

        return Ok(statistics);
    }
}
