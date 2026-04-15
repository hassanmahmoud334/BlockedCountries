using BlockedCountries.Repositories;

namespace BlockedCountries.BackgroundServices;

public class TemporaryBlockCleanupService : BackgroundService
{
    private readonly ILogger<TemporaryBlockCleanupService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(5);

    public TemporaryBlockCleanupService(
        ILogger<TemporaryBlockCleanupService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TemporaryBlockCleanupService started");

        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformCleanupAsync(stoppingToken);
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("TemporaryBlockCleanupService is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during temporary block cleanup");
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
        }

        _logger.LogInformation("TemporaryBlockCleanupService stopped");
    }

    private async Task PerformCleanupAsync(CancellationToken stoppingToken)
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var temporaryBlockRepository = scope.ServiceProvider
                .GetRequiredService<ITemporaryBlockRepository>();

            var expiredBlocks = await temporaryBlockRepository.GetExpiredTemporaryBlocksAsync();

            if (expiredBlocks.Count == 0)
            {
                _logger.LogDebug("No expired temporary blocks to clean up");
                return;
            }

            int removedCount = await temporaryBlockRepository.RemoveExpiredBlocksAsync();

            _logger.LogInformation(
                "Temporary block cleanup completed - Found: {ExpiredCount}, Removed: {RemovedCount}",
                expiredBlocks.Count, removedCount);

            if (removedCount > 0)
            {
                foreach (var block in expiredBlocks.Take(10))
                {
                    _logger.LogDebug(
                        "Removed expired temporary block - Country: {CountryCode}, Expired at: {ExpiresAt:u}",
                        block.CountryCode, block.ExpiresAt);
                }
            }
        }
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("TemporaryBlockCleanupService is starting");
        return base.StartAsync(cancellationToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("TemporaryBlockCleanupService is stopping");
        return base.StopAsync(cancellationToken);
    }
}
