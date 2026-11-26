using EduQuest.Application.Abstractions.Sheets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.BackgroundWorkers;

public sealed class LoginRegistryFullReconcileWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<LoginRegistryFullReconcileWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<ILoginRegistrySyncService>();
                await syncService.SynchronizeAsync("FullReconcile", null, null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception during LoginRegistryFullReconcileWorker tick.");
            }
        }
    }
}
