using EduQuest.Application.Abstractions.Billing;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.Billing;
using EduQuest.Infrastructure.Persistence.Repositories.Billing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoExpense;

internal static class ZohoExpenseServiceRegistration
{
    public static IServiceCollection AddEduQuestPurchaseRequests(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ZohoExpenseOptions>()
            .Bind(configuration.GetSection(ZohoExpenseOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ZohoExpenseOptions>, ZohoExpenseOptionsValidator>();

        // No request logging, so the sign-in header can never reach a log. No redirects, so an answer
        // cannot send the request to another address.
        services.AddHttpClient(ZohoExpenseClient.HttpClientName, (sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<ZohoExpenseOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
            .RemoveAllLoggers();

        services.AddScoped<IPurchaseRequestProfileRepository, PurchaseRequestProfileRepository>();
        services.AddScoped<IPurchaseRequestRepository, PurchaseRequestRepository>();
        services.AddScoped<IPaymentsDueReader, PaymentsDueReader>();
        services.AddSingleton<IRenewalSummaryRenderer, RenewalSummaryPdfRenderer>();
        services.AddSingleton<IPurchaseRequestAutomation, ZohoPurchaseRequestAutomation>();
        services.AddSingleton<IZohoAccessTokenProvider, LocalTestZohoAccessTokenProvider>();
        services.AddSingleton<IZohoExpenseClient, ZohoExpenseClient>();
        services.AddSingleton<PurchaseRequestStore>();
        services.AddSingleton<PurchaseRequestPlanner>();
        services.AddSingleton<ZohoPurchaseRequestSender>();
        services.AddSingleton<PurchaseRequestSchedulerWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<PurchaseRequestSchedulerWorker>());
        return services;
    }
}
