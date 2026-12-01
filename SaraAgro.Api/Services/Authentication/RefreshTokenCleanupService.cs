
using Microsoft.EntityFrameworkCore;
using SaraAgro.Api.Data;

namespace SaraAgro.Api.Services.Authentication;

public sealed class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    private static readonly TimeSpan CleanupInterval =
        TimeSpan.FromHours(24);

    private static readonly TimeSpan RetentionPeriod =
        TimeSpan.FromDays(30);

    public RefreshTokenCleanupService(
        IServiceScopeFactory scopeFactory,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        // Delay initial cleanup until application startup settles.
        await Task.Delay(
            TimeSpan.FromMinutes(2),
            stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Refresh-token cleanup failed.");
            }

            await Task.Delay(
                CleanupInterval,
                stoppingToken);
        }
    }

    private async Task CleanupAsync(
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<SaraAgroDbContext>();

        var cutoff = DateTime.UtcNow.Subtract(RetentionPeriod);

        var deleted = await dbContext.RefreshTokens
            .Where(x =>
                (x.ExpiresAt < cutoff) ||
                (x.RevokedAt != null && x.RevokedAt < cutoff))
            .ExecuteDeleteAsync(cancellationToken);

        _logger.LogInformation(
            "Refresh-token cleanup completed. Deleted {Count} records.",
            deleted);
    }
}
