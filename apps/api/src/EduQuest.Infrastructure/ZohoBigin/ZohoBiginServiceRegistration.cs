using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.Persistence.Repositories.Integrations;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoBigin;

internal static class ZohoBiginServiceRegistration
{
    public static IServiceCollection AddEduQuestZohoBigin(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ZohoBiginOptions>(
            configuration.GetSection(ZohoBiginOptions.SectionName));

        services.AddHttpClient(ZohoBiginOAuthService.OAuthHttpClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<ZohoBiginOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.RequestTimeoutSeconds, 5, 60));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();

        services.AddHttpClient(ZohoBiginApiClient.ApiHttpClientName, (sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<ZohoBiginOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.RequestTimeoutSeconds, 5, 60));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();

        services.AddSingleton<IZohoBiginTokenProtector, AesGcmZohoBiginTokenProtector>();
        services.AddSingleton<ZohoBiginApiClient>();
        services.AddScoped<IZohoBiginOAuthService, ZohoBiginOAuthService>();
        services.AddScoped<IZohoBiginConnectionRepository, ZohoBiginConnectionRepository>();
        services.AddScoped<ZohoBiginTokenManager>();
        services.AddScoped<IZohoBiginPreflightVerifier, ZohoBiginPreflightVerifier>();
        services.AddScoped<IZohoBiginSyncOrchestrator, ZohoBiginSyncOrchestrator>();
        services.AddScoped<IZohoBiginCrmDataSource, ZohoBiginCrmDataSource>();
        services.AddHostedService<ZohoBiginSyncWorker>();

        return services;
    }
}
