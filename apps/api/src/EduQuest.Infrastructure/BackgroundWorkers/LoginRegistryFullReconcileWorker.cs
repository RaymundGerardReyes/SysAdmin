using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Infrastructure.GoogleSheets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.BackgroundWorkers;

public sealed class LoginRegistryFullReconcileWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<GoogleSheetsOptions> sheetsOptions,
    ILogger<LoginRegistryFullReconcileWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var spreadsheetId = sheetsOptions.Value.LoginRegistrySpreadsheetId;
            if (string.IsNullOrWhiteSpace(spreadsheetId))
            {
                continue;
            }

            try
            {
                using var scope = scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<ILoginRegistrySyncService>();
                await syncService.SynchronizeAsync("FullReconcile", spreadsheetId, null, stoppingToken);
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
