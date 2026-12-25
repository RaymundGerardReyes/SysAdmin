using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.Persistence.Repositories.Reporting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal static class CrmIntelligenceServiceRegistration
{
    public static IServiceCollection AddEduQuestCrmIntelligence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<CrmIntelligenceOptions>(
            configuration.GetSection(CrmIntelligenceOptions.SectionName));
        services.AddHttpClient("GoogleChatUploadApi", client =>
        {
            client.BaseAddress = new Uri("https://chat.googleapis.com/upload/v1/");
            client.Timeout = TimeSpan.FromSeconds(45);
        });

        services.AddScoped<CrmDirectoryMatcher>();
        services.AddScoped<GoogleChatAttachmentUploader>();
        services.AddScoped<ICrmItineraryService, CrmItineraryService>();
        services.AddScoped<ICrmActivityService, CrmActivityService>();
        services.AddScoped<ICrmDistributionRepository, CrmDistributionRepository>();
        services.AddScoped<CrmScheduledAutoSendRunner>();
        services.AddScoped<ICrmChatDistributionGateway, CrmChatDistributionService>();

        services.AddScoped<IOutboxEventHandler, CrmReportDispatchOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, CrmScheduleDueOutboxHandler>();
        services.AddHostedService<CrmAutoSendSchedulerWorker>();

        return services;
    }
}
