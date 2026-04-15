using BlockedCountries.Models;
using BlockedCountries.Models.Dtos;
using BlockedCountries.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BlockedCountries.Controllers;
[ApiController]
[Route("api/countries")]
[Produces("application/json")]
public class CountriesController : ControllerBase
{
    private readonly IBlockedCountriesRepository _blockedCountriesRepository;
    private readonly ITemporaryBlockRepository _temporaryBlockRepository;
    private readonly ILogger<CountriesController> _logger;

    public CountriesController(
        IBlockedCountriesRepository blockedCountriesRepository,
        ITemporaryBlockRepository temporaryBlockRepository,
        ILogger<CountriesController> logger)
    {
        _blockedCountriesRepository = blockedCountriesRepository;
        _temporaryBlockRepository = temporaryBlockRepository;
        _logger = logger;
    }

    [HttpPost("block")]
    [ProducesResponseType(typeof(BlockCountryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockCountryResponse>> BlockCountry([FromBody] BlockCountryRequest request)
    {
        if (request == null)
        {
            _logger.LogWarning("BlockCountry called with null request");
            return BadRequest(new { error = "Request body cannot be null" });
        }

        if (string.IsNullOrWhiteSpace(request.CountryCode))
        {
            _logger.LogWarning("BlockCountry called with empty country code");
            return BadRequest(new { error = "Country code is required" });
        }

        var countryCode = request.CountryCode.Trim().ToUpper();

        // Validate country code format (ISO 2-letter code)
        if (countryCode.Length != 2 || !countryCode.All(char.IsLetter))
        {
            _logger.LogWarning("BlockCountry called with invalid country code: {CountryCode}", countryCode);
            return BadRequest(new { error = "Country code must be a 2-letter ISO code (e.g., 'US', 'EG')" });
        }

        // Check if already blocked
        var existing = await _blockedCountriesRepository.GetBlockedCountryAsync(countryCode);
        if (existing != null)
        {
            _logger.LogWarning("Attempt to block already blocked country: {CountryCode}", countryCode);
            return Conflict(new { error = $"Country {countryCode} is already in the blocked list" });
        }

        // Create blocked country record
        var countryName = !string.IsNullOrWhiteSpace(request.CountryName)
            ? request.CountryName.Trim()
            : GetCountryName(countryCode); // Use default if not provided

        var blockedCountry = new BlockedCountry
        {
            CountryCode = countryCode,
            CountryName = countryName,
            BlockedAt = DateTime.UtcNow
        };

        var result = await _blockedCountriesRepository.AddBlockedCountryAsync(blockedCountry);

        if (!result)
        {
            _logger.LogError("Failed to block country: {CountryCode}", countryCode);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { error = "Failed to block country" });
        }

        _logger.LogInformation("Country blocked successfully: {CountryCode} - {CountryName}", countryCode, countryName);

        var response = new BlockCountryResponse
        {
            CountryCode = countryCode,
            CountryName = countryName,
            Message = $"Country {countryCode} has been added to the blocked list"
        };

        return CreatedAtAction(nameof(GetBlockedCountry), 
            new { countryCode }, response);
    }

    [HttpDelete("block/{countryCode}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteBlockedCountry(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            _logger.LogWarning("DeleteBlockedCountry called with empty country code");
            return BadRequest(new { error = "Country code is required" });
        }

        countryCode = countryCode.Trim().ToUpper();

        // Validate country code format
        if (countryCode.Length != 2 || !countryCode.All(char.IsLetter))
        {
            _logger.LogWarning("DeleteBlockedCountry called with invalid country code: {CountryCode}", countryCode);
            return BadRequest(new { error = "Country code must be a 2-letter ISO code" });
        }

        // Check if country exists in blocked list
        var existing = await _blockedCountriesRepository.GetBlockedCountryAsync(countryCode);
        if (existing == null)
        {
            _logger.LogWarning("Attempt to delete non-existent blocked country: {CountryCode}", countryCode);
            return NotFound(new { error = $"Country {countryCode} is not in the blocked list" });
        }

        // Remove from repository
        var result = await _blockedCountriesRepository.RemoveBlockedCountryAsync(countryCode);

        if (!result)
        {
            _logger.LogError("Failed to remove blocked country: {CountryCode}", countryCode);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Failed to remove country from blocked list" });
        }

        _logger.LogInformation("Country unblocked successfully: {CountryCode}", countryCode);

        return Ok(new { message = $"Country {countryCode} has been removed from the blocked list" });
    }

    [HttpGet("blocked")]
    [ProducesResponseType(typeof(PaginatedResponse<BlockedCountry>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResponse<BlockedCountry>>> GetBlockedCountries(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null)
    {
        // Validate pagination parameters
        if (page < 1)
        {
            _logger.LogWarning("GetBlockedCountries called with invalid page: {Page}", page);
            return BadRequest(new { error = "Page number must be greater than 0" });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            _logger.LogWarning("GetBlockedCountries called with invalid pageSize: {PageSize}", pageSize);
            return BadRequest(new { error = "Page size must be between 1 and 100" });
        }

        List<BlockedCountry> allCountries;

        if (!string.IsNullOrWhiteSpace(search))
        {
            _logger.LogInformation("Searching blocked countries with term: {SearchTerm}", search);
            allCountries = await _blockedCountriesRepository.SearchBlockedCountriesAsync(search);
        }
        else
        {
            allCountries = await _blockedCountriesRepository.GetAllBlockedCountriesAsync();
        }

        // Sort by country code
        var sortedCountries = allCountries
            .OrderBy(c => c.CountryCode)
            .ToList();

        // Apply pagination
        var totalCount = sortedCountries.Count;
        var skip = (page - 1) * pageSize;
        var items = sortedCountries
            .Skip(skip)
            .Take(pageSize)
            .ToList();

        _logger.LogInformation("Retrieved blocked countries - Page: {Page}, PageSize: {PageSize}, Total: {Total}", 
            page, pageSize, totalCount);

        var response = new PaginatedResponse<BlockedCountry>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return Ok(response);
    }

    [HttpGet("blocked/{countryCode}")]
    [ProducesResponseType(typeof(BlockedCountry), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BlockedCountry>> GetBlockedCountry(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return BadRequest(new { error = "Country code is required" });
        }

        countryCode = countryCode.Trim().ToUpper();

        if (countryCode.Length != 2 || !countryCode.All(char.IsLetter))
        {
            return BadRequest(new { error = "Country code must be a 2-letter ISO code" });
        }

        var country = await _blockedCountriesRepository.GetBlockedCountryAsync(countryCode);

        if (country == null)
        {
            _logger.LogWarning("Attempted to retrieve non-existent blocked country: {CountryCode}", countryCode);
            return NotFound(new { error = $"Country {countryCode} is not in the blocked list" });
        }

        return Ok(country);
    }

    [HttpPost("temporal-block")]
    [ProducesResponseType(typeof(BlockCountryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockCountryResponse>> TemporarilyBlockCountry([FromBody] TemporalBlockRequest request)
    {
        // Validate input
        if (request == null)
        {
            _logger.LogWarning("TemporarilyBlockCountry called with null request");
            return BadRequest(new { error = "Request body cannot be null" });
        }

        if (string.IsNullOrWhiteSpace(request.CountryCode))
        {
            _logger.LogWarning("TemporarilyBlockCountry called with empty country code");
            return BadRequest(new { error = "Country code is required" });
        }

        var countryCode = request.CountryCode.Trim().ToUpper();

        // Validate country code format
        if (countryCode.Length != 2 || !countryCode.All(char.IsLetter))
        {
            _logger.LogWarning("TemporarilyBlockCountry called with invalid country code: {CountryCode}", countryCode);
            return BadRequest(new { error = "Country code must be a 2-letter ISO code (e.g., 'US', 'EG')" });
        }

        // Validate duration
        if (request.DurationMinutes < 1 || request.DurationMinutes > 1440)
        {
            _logger.LogWarning("TemporarilyBlockCountry called with invalid duration: {Duration}", request.DurationMinutes);
            return BadRequest(new { error = "Duration must be between 1 and 1440 minutes (24 hours)" });
        }

        // Check if already temporarily blocked
        var existingTempBlock = await _temporaryBlockRepository.GetTemporaryBlockAsync(countryCode);
        if (existingTempBlock != null)
        {
            _logger.LogWarning("Attempt to add temporary block for already temporarily blocked country: {CountryCode}", countryCode);
            return Conflict(new { error = $"Country {countryCode} is already temporarily blocked until {existingTempBlock.ExpiresAt:u}" });
        }

        // Create temporary block
        var tempBlock = new TemporaryBlock
        {
            CountryCode = countryCode,
            ExpiresAt = DateTime.UtcNow.AddMinutes(request.DurationMinutes),
            CreatedAt = DateTime.UtcNow
        };

        // Add to repository
        var result = await _temporaryBlockRepository.AddTemporaryBlockAsync(tempBlock);

        if (!result)
        {
            _logger.LogError("Failed to add temporary block for country: {CountryCode}", countryCode);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Failed to add temporary block" });
        }

        _logger.LogInformation(
            "Country temporarily blocked - Code: {CountryCode}, Duration: {Minutes} minutes, Expires: {ExpiresAt:u}",
            countryCode, request.DurationMinutes, tempBlock.ExpiresAt);

        var countryName = GetCountryName(countryCode);
        var response = new BlockCountryResponse
        {
            CountryCode = countryCode,
            CountryName = countryName,
            Message = $"Country {countryCode} has been temporarily blocked for {request.DurationMinutes} minutes (until {tempBlock.ExpiresAt:u})"
        };

        return CreatedAtAction(nameof(GetBlockedCountry),
            new { countryCode }, response);
    }

    private static string GetCountryName(string countryCode)
    {
        var countryNames = new Dictionary<string, string>
        {
            { "US", "United States" },
            { "GB", "United Kingdom" },
            { "EG", "Egypt" },
            { "RU", "Russia" },
            { "CN", "China" },
            { "IN", "India" },
            { "DE", "Germany" },
            { "FR", "France" },
            { "JP", "Japan" },
            { "BR", "Brazil" },
            { "CA", "Canada" },
            { "AU", "Australia" },
            { "MX", "Mexico" },
            { "IT", "Italy" },
            { "ES", "Spain" },
            { "NL", "Netherlands" },
            { "SE", "Sweden" },
            { "NO", "Norway" },
            { "DK", "Denmark" },
            { "CH", "Switzerland" },
            // Add more as needed
        };

        return countryNames.ContainsKey(countryCode) 
            ? countryNames[countryCode] 
            : countryCode; // Return code if name not found
    }
}
