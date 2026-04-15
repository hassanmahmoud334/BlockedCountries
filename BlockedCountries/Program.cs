using BlockedCountries.BackgroundServices;
using BlockedCountries.Configuration;
using BlockedCountries.Middleware;
using BlockedCountries.Repositories;
using BlockedCountries.Repositories.Utilities;
using BlockedCountries.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = Path.Combine(AppContext.BaseDirectory, "BlockedCountries.xml");
    if (File.Exists(xmlFile))
    {
        options.IncludeXmlComments(xmlFile);
    }
});

builder.Services.AddProblemDetails();

builder.Services.Configure<GeolocationApiSettings>(
    builder.Configuration.GetSection("GeolocationApi"));

builder.Services.AddSingleton<IExpirationService, TemporaryBlockExpirationService>();
builder.Services.AddScoped<IIpValidationService, IpValidationService>();
builder.Services.AddHttpClient<IGeolocationApiClient, IpapiGeolocationApiClient>();
builder.Services.AddScoped<IIpLookupService, GeolocationService>();
builder.Services.AddScoped<IGeolocationService>(provider => 
    provider.GetRequiredService<IIpLookupService>() as IGeolocationService 
    ?? throw new InvalidOperationException("GeolocationService not configured"));

builder.Services.AddSingleton<IBlockedCountriesRepository, BlockedCountriesRepository>();
builder.Services.AddSingleton<ITemporaryBlockRepository, TemporaryBlockRepository>();
builder.Services.AddSingleton<IBlockedAttemptLogRepository, BlockedAttemptLogRepository>();

builder.Services.AddHostedService<TemporaryBlockCleanupService>();

var app = builder.Build();

app.UseGlobalExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Blocked Countries API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
