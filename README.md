# Blocked Countries Management API

## Overview

A robust .NET Core Web API for managing blocked countries and validating IP addresses using third-party geolocation APIs. The application uses in-memory data storage with thread-safe collections and includes automatic background cleanup services.

## Features

✅ **Country Management**
- Block/unblock countries permanently
- Temporarily block countries with auto-expiration
- List blocked countries with pagination and search
- Validate country codes (ISO 2-letter format)

✅ **IP Operations**
- Lookup country information by IP address
- Automatic IP detection from HTTP context (with proxy support)
- Check if caller's IP is blocked
- Automatic logging of all block checks

✅ **Logging & Monitoring**
- Track all blocked/allowed attempts
- Filter logs by IP address or country code
- View statistics and analytics
- Paginated log retrieval

✅ **Background Services**
- Automatic cleanup of expired temporary blocks (every 5 minutes)
- Thread-safe in-memory storage (ConcurrentDictionary)
- Graceful error handling and recovery

✅ **API Documentation**
- Full Swagger/OpenAPI documentation
- XML code comments for all endpoints
- Comprehensive error responses with trace IDs

## Technology Stack

- **.NET Version**: 10 (net10.0)
- **Framework**: ASP.NET Core Web API
- **API Documentation**: Swagger/Swashbuckle
- **In-Memory Storage**: ConcurrentDictionary, List<T>
- **External APIs**: ipapi.co or IPGeolocation.io
- **Logging**: Built-in ILogger
- **HTTP Client**: HttpClient with built-in retry logic

## Project Structure

```
BlockedCountries/
├── Controllers/              # API endpoints
│   ├── CountriesController.cs
│   ├── IPController.cs
│   └── LogsController.cs
├── Models/                   # Data models and DTOs
│   ├── BlockedCountry.cs
│   ├── TemporaryBlock.cs
│   ├── BlockedAttemptLog.cs
│   ├── Dtos.cs
│   └── ErrorResponse.cs
├── Services/                 # Business logic
│   ├── IGeolocationService.cs
│   └── GeolocationService.cs
├── Repositories/             # Data access layer
│   ├── IRepositories.cs
│   └── Repositories.cs
├── Utilities/                # Helper functions
│   └── IpHelper.cs
├── Configuration/            # Settings models
│   └── GeolocationApiSettings.cs
├── Middleware/               # Custom middleware
│   └── GlobalExceptionHandlerMiddleware.cs
├── BackgroundServices/       # Background workers
│   └── TemporaryBlockCleanupService.cs
├── Program.cs               # Application startup
├── appsettings.json         # Configuration (release)
└── appsettings.Development.json  # Configuration (development)
```

## Getting Started

### Prerequisites

- .NET 10.0 SDK or later
- An API key from [ipapi.co](https://ipapi.co) or [IPGeolocation.io](https://ipgeolocation.io)

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd BlockedCountries
   ```

2. **Configure API Key**
   
   Edit `appsettings.json` and add your geolocation API key:
   ```json
   {
     "GeolocationApi": {
       "Provider": "ipapi",
       "ApiKey": "YOUR_API_KEY_HERE",
       "BaseUrl": "https://ipapi.co",
       "TimeoutSeconds": 10,
       "EnableRetry": true,
       "MaxRetries": 3
     }
   }
   ```

3. **Build the project**
   ```bash
   dotnet build
   ```

4. **Run the application**
   ```bash
   dotnet run
   ```

5. **Access Swagger UI**
   
   Open browser and navigate to: `https://localhost:7000` or `http://localhost:5000`

## API Endpoints

### Countries Management

#### Block a Country
**POST** `/api/countries/block`

Request:
```json
{
  "countryCode": "EG",
  "countryName": "Egypt"
}
```

Response (201 Created):
```json
{
  "countryCode": "EG",
  "countryName": "Egypt",
  "message": "Country EG has been added to the blocked list"
}
```

#### Delete Blocked Country
**DELETE** `/api/countries/block/{countryCode}`

Response (200 OK):
```json
{
  "message": "Country EG has been removed from the blocked list"
}
```

#### List Blocked Countries
**GET** `/api/countries/blocked?page=1&pageSize=10&search=eg`

Query Parameters:
- `page` (int, default: 1) - Page number
- `pageSize` (int, default: 10, max: 100) - Items per page
- `search` (string, optional) - Filter by country code or name

Response (200 OK):
```json
{
  "items": [
    {
      "countryCode": "EG",
      "countryName": "Egypt",
      "blockedAt": "2026-04-13T10:30:00Z"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

#### Temporarily Block a Country
**POST** `/api/countries/temporal-block`

Request:
```json
{
  "countryCode": "RU",
  "durationMinutes": 120
}
```

Response (201 Created):
```json
{
  "countryCode": "RU",
  "countryName": "Russia",
  "message": "Country RU has been temporarily blocked for 120 minutes (until 2026-04-13T12:30:00Z)"
}
```

Validation:
- `durationMinutes`: 1-1440 (24 hours max)
- Returns 409 Conflict if already temporarily blocked

---

### IP Operations

#### Lookup IP Address
**GET** `/api/ip/lookup?ipAddress=8.8.8.8`

Query Parameters:
- `ipAddress` (string, optional) - IP to lookup. If omitted, uses caller's IP

Response (200 OK):
```json
{
  "ipAddress": "8.8.8.8",
  "countryCode": "US",
  "countryName": "United States",
  "city": "Mountain View",
  "isp": "Google LLC",
  "timezone": "America/Los_Angeles"
}
```

#### Check if IP is Blocked
**GET** `/api/ip/check-block`

Response (200 OK):
```json
{
  "ipAddress": "203.0.113.45",
  "countryCode": "EG",
  "isBlocked": true,
  "status": "PERMANENTLY_BLOCKED"
}
```

**Status Values:**
- `ALLOWED` - IP is not blocked
- `PERMANENTLY_BLOCKED` - Country is in permanent block list
- `TEMPORARILY_BLOCKED` - Country has active temporary block

---

### Logging

#### Get All Blocked Attempts
**GET** `/api/logs/blocked-attempts?page=1&pageSize=20`

Query Parameters:
- `page` (int, default: 1)
- `pageSize` (int, default: 20, max: 100)

Response (200 OK):
```json
{
  "items": [
    {
      "ipAddress": "203.0.113.45",
      "timestamp": "2026-04-13T10:25:00Z",
      "countryCode": "EG",
      "isBlocked": true,
      "userAgent": "Mozilla/5.0..."
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 150,
  "totalPages": 8
}
```

#### Get Only Blocked Attempts
**GET** `/api/logs/blocked-attempts/blocked-only?page=1&pageSize=20`

Same as above but filters only blocked attempts.

#### Get Logs by IP
**GET** `/api/logs/blocked-attempts/ip/203.0.113.45`

Response (200 OK):
```json
[
  {
    "ipAddress": "203.0.113.45",
    "timestamp": "2026-04-13T10:25:00Z",
    "countryCode": "EG",
    "isBlocked": true,
    "userAgent": "Mozilla/5.0..."
  }
]
```

#### Get Logs by Country
**GET** `/api/logs/blocked-attempts/country/EG`

Response (200 OK):
```json
[
  {
    "ipAddress": "203.0.113.45",
    "timestamp": "2026-04-13T10:25:00Z",
    "countryCode": "EG",
    "isBlocked": true,
    "userAgent": "Mozilla/5.0..."
  }
]
```

#### Get Statistics
**GET** `/api/logs/statistics`

Response (200 OK):
```json
{
  "totalAttempts": 500,
  "blockedAttempts": 150,
  "allowedAttempts": 350,
  "blockedPercentage": 30,
  "uniqueIpAddresses": 125,
  "uniqueCountries": 45,
  "firstLogTime": "2026-04-13T09:00:00Z",
  "lastLogTime": "2026-04-13T10:30:00Z"
}
```

---

## Error Handling

All error responses include:
- HTTP Status Code
- Error Message
- Details (optional)
- Trace ID (for correlation)
- ValidationErrors (for validation failures)

Example 400 Bad Request:
```json
{
  "status": 400,
  "message": "Invalid argument provided",
  "details": "Country code must be a 2-letter ISO code",
  "timestamp": "2026-04-13T10:30:00Z",
  "traceId": "0HN5QE1G7JFMQ:00000001"
}
```

Example 409 Conflict:
```json
{
  "status": 409,
  "message": "Country EG is already in the blocked list",
  "timestamp": "2026-04-13T10:30:00Z",
  "traceId": "0HN5QE1G7JFMQ:00000002"
}
```

---

## HTTP Status Codes

| Code | Meaning |
|------|---------|
| 200 | OK - Request successful |
| 201 | Created - Resource created successfully |
| 400 | Bad Request - Invalid input or validation failed |
| 404 | Not Found - Resource doesn't exist |
| 409 | Conflict - Resource conflict (e.g., duplicate) |
| 500 | Internal Server Error - Server error |
| 503 | Service Unavailable - External API unavailable |

---

## Configuration

### appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "GeolocationApi": {
    "Provider": "ipapi",
    "ApiKey": "YOUR_API_KEY_HERE",
    "BaseUrl": "https://ipapi.co",
    "TimeoutSeconds": 10,
    "EnableRetry": true,
    "MaxRetries": 3
  },
  "AllowedHosts": "*"
}
```

### Configuration Settings

- **Provider**: API provider to use (currently supports "ipapi")
- **ApiKey**: Your API key from the geolocation service
- **BaseUrl**: API endpoint URL
- **TimeoutSeconds**: HTTP request timeout
- **EnableRetry**: Enable automatic retry on failure
- **MaxRetries**: Maximum number of retry attempts

---

## Background Services

### Temporary Block Cleanup Service

Runs every 5 minutes to remove expired temporary blocks:
- Automatically started with the application
- Graceful error handling
- Detailed logging of cleanup operations
- Thread-safe operations using DI scopes

Logs:
```
info: TemporaryBlockCleanupService started
dbug: No expired temporary blocks to clean up
...
info: Temporary block cleanup completed - Found: 2, Removed: 2
```

---

## IP Address Detection

The API automatically extracts the caller's real IP address from HttpContext by checking:

1. `X-Forwarded-For` header (proxies, CDNs like Cloudflare)
2. `X-Real-IP` header (some proxies)
3. `CF-Connecting-IP` header (Cloudflare)
4. `RemoteIpAddress` (fallback)

This ensures accurate geolocation even behind proxies and load balancers.

---

## Thread Safety

All in-memory storage is thread-safe:
- **Blocked Countries**: ConcurrentDictionary<string, BlockedCountry>
- **Temporary Blocks**: ConcurrentDictionary<string, TemporaryBlock>
- **Logs**: List<BlockedAttemptLog> with lock object

Supports concurrent requests without data corruption.

---

## Development

### Build

```bash
dotnet build
```

### Run

```bash
dotnet run
```

### Watch Mode

```bash
dotnet watch run
```

### Publish

```bash
dotnet publish -c Release
```

---

## Testing the API

### Using cURL

```bash
# Block a country
curl -X POST https://localhost:5001/api/countries/block \
  -H "Content-Type: application/json" \
  -d '{"countryCode":"EG"}'

# Check if IP is blocked
curl -X GET https://localhost:5001/api/ip/check-block

# View logs
curl -X GET https://localhost:5001/api/logs/blocked-attempts
```

### Using Swagger UI

1. Navigate to `https://localhost:5001`
2. Try out endpoints directly from the browser
3. See request/response examples
4. View documentation for each endpoint

---

## Logging

The application uses ASP.NET Core's built-in logging:

- **Information**: API operation summaries
- **Warning**: Invalid inputs, conflicts, external API issues
- **Error**: Unexpected errors, critical failures
- **Debug**: Detailed operations (cleanup, expired blocks)

Set in `appsettings.json`:
```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "Microsoft.AspNetCore": "Warning",
    "BlockedCountries": "Debug"
  }
}
```

---

## Deployment

### Docker

Create a `Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 80 443
ENTRYPOINT ["dotnet", "BlockedCountries.dll"]
```

Build and run:
```bash
docker build -t blocked-countries .
docker run -p 8080:80 -e GeolocationApi__ApiKey=YOUR_KEY blocked-countries
```

### Environment Variables

Set configuration via environment variables:
```bash
export GeolocationApi__ApiKey=your_key_here
export GeolocationApi__Provider=ipapi
dotnet run
```

---

## Performance Considerations

- **In-Memory Storage**: Fast O(1) lookups for country blocks
- **Pagination**: Limits memory usage for large log datasets
- **Background Cleanup**: Runs every 5 minutes, non-blocking
- **Caching**: Country codes are uppercase and cached
- **Connection Pooling**: HttpClient reuses connections

---

## Limitations

- **No Database**: All data is lost on application restart
- **Single Instance**: Not scalable across multiple servers
- **Rate Limiting**: Depends on external API rate limits
- **IP Validation**: Supports IPv4 and IPv6

For production with persistence, consider:
- Adding a database (SQL Server, PostgreSQL)
- Distributed caching (Redis)
- Message queues for background jobs
- Kubernetes deployment

---

## Security Considerations

- Validate all IP addresses before geolocation lookup
- Filter private IP ranges (10.*, 172.16.*, 192.168.*, loopback)
- Use HTTPS in production
- Keep API keys secure (use environment variables)
- Monitor logs for suspicious activity
- Implement rate limiting for production

---

## Future Enhancements

- [ ] Database persistence
- [ ] API key authentication
- [ ] Rate limiting middleware
- [ ] Admin dashboard
- [ ] Batch operations
- [ ] Webhook notifications
- [ ] IP whitelist support
- [ ] Custom API key management
- [ ] WebSocket connections for real-time logs

---

## Support

For issues or questions:
1. Check the Swagger documentation at `/`
2. Review log files for errors
3. Verify API key configuration
4. Check external API status

---

## License

MIT License - feel free to use this project as needed.

---

## Authors

Built as a .NET Core assignment project.
