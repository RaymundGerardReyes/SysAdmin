using EduQuest.Api.Endpoints.Reporting.Exports;
using System.Net;
using EduQuest.Api.Endpoints.Access;
using EduQuest.Api.Endpoints.Billing;
using EduQuest.Api.Endpoints.Core;
using EduQuest.Api.Endpoints.Governance;
using EduQuest.Api.Endpoints.Health;
using EduQuest.Api.Endpoints.Identity;
using EduQuest.Api.Endpoints.Integrations;
using EduQuest.Api.Endpoints.Migration;
using EduQuest.Api.Endpoints.Notifications;
using EduQuest.Api.Endpoints.Reporting;
using EduQuest.Api.Extensions;
using EduQuest.Api.Middleware;
using EduQuest.Application;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.Observability;
using EduQuest.Infrastructure.Persistence.Seeding;
using EduQuest.Infrastructure.Security;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection.Extensions;

var builder = WebApplication.CreateBuilder(args);
var isOpenApiExport = args.Contains("--export-openapi", StringComparer.Ordinal);
if (isOpenApiExport)
{
    builder.Configuration["ConnectionStrings:EduQuestDb"] ??=
        "Host=localhost;Port=5432;Database=openapi_export;Username=postgres;Password=openapi_export";
    builder.Configuration["Security:CloudflareAccess:RequireCloudflareJwt"] = "false";
}

builder.Host.UseDefaultServiceProvider((_, options) =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Services.AddProblemDetails();
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Servers?.Clear();
        return Task.CompletedTask;
    });
    options.AddOperationTransformer(OpenApiContractHardeningTransformer.TransformAsync);
});
builder.Services.AddEduQuestApplication();
builder.Services.AddEduQuestInfrastructure(builder.Configuration);
builder.Services.AddEduQuestRateLimiting(builder.Configuration);
if (isOpenApiExport)
{
    builder.Services.RemoveAll<IHostedService>();
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 2;

    var cfSection = builder.Configuration.GetSection(CloudflareAccessOptions.SectionName);
    var cfOptions = cfSection.Get<CloudflareAccessOptions>() ?? new CloudflareAccessOptions();

    foreach (var cidr in cfOptions.TrustedProxyCidrs)
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
    }

    foreach (var ip in cfOptions.TrustedProxyIps)
    {
        options.KnownProxies.Add(IPAddress.Parse(ip));
    }
});

var app = builder.Build();

// Exact edge middleware order: Proxy -> 0b Correlation -> 0c Security Headers -> 1 Exceptions -> 1b Rate Limiter -> 2 Cloudflare JWT/IP -> 3 Session Revocation
app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<UnderstandableExceptionMiddleware>();
app.UseRateLimiter();
app.UseMiddleware<CloudflareRealIpAndJwtMiddleware>();
app.UseMiddleware<SessionRevocationValidationMiddleware>();

if (app.Environment.IsDevelopment() || isOpenApiExport)
{
    app.MapOpenApi();
}

app.MapHealthEndpoints();
app.MapGoogleAuthEndpoints();
app.MapSessionEndpoints();
app.MapUserAndAccessControlEndpoints();
app.MapAuditEndpoints();
app.MapSafeRestoreEndpoints();
app.MapSectionVisibilityEndpoints();
app.MapOutboxDeadLetterEndpoints();
app.MapDepartmentEndpoints();
app.MapEmployeeEndpoints();
app.MapServiceEndpoints();
app.MapServiceAccountEndpoints();
app.MapAccessAssignmentEndpoints();
app.MapCredentialReleaseEndpoints();
app.MapSubscriptionEndpoints();
app.MapPaymentEndpoints();
app.MapPurchaseRequestEndpoints();
app.MapNotificationEndpoints();
app.MapEmployeeChatIdentityEndpoints();
app.MapReportingEndpoints();
app.MapReportingFileExportEndpoints();
app.MapCrmIntelligenceEndpoints();
app.MapCrmDistributionEndpoints();
app.MapMigrationContractEndpoints();
app.MapMigrationRehearsalEndpoints();
app.MapLoginRegistrySyncEndpoints();
app.MapGoogleChatInboxEndpoints();
app.MapZohoBiginEndpoints();

var exportIdx = Array.IndexOf(args, "--export-openapi");
if (exportIdx >= 0 && exportIdx + 1 < args.Length)
{
    var outputPath = Path.GetFullPath(args[exportIdx + 1]);
    Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    app.Urls.Clear();
    app.Urls.Add("http://127.0.0.1:0");
    await app.StartAsync();
    try
    {
        var address = app.Urls.First();
        using var handler = new SocketsHttpHandler { UseProxy = false };
        using var http = new HttpClient(handler) { BaseAddress = new Uri(address) };
        var openApiJson = await http.GetStringAsync("/openapi/v1.json");
        await File.WriteAllTextAsync(outputPath, openApiJson);
    }
    finally
    {
        await app.StopAsync();
    }

    return;
}

if (args.Contains("--seed-permissions", StringComparer.Ordinal))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<PermissionCatalogSeeder>();
    var inserted = await seeder.SeedAsync();
    Console.WriteLine($"PermissionCatalogSeeder completed. Inserted {inserted} new permission(s).");
    return;
}

if (args.Contains("--seed-bootstrap", StringComparer.Ordinal))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<BootstrapSeeder>();
    var result = await seeder.SeedAsync();
    Console.WriteLine(
        $"BootstrapSeeder completed: +{result.PermissionsInserted} perm(s), +{result.RolesCreated} role(s), +{result.RolePermissionsAdded} mapping(s). {result.Message}");
    return;
}

await app.RunAsync();

// Enables WebApplicationFactory<Program> in Slice 1+ Testcontainers integration tests.
public partial class Program;
