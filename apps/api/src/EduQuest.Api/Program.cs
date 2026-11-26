using System.Net;
using EduQuest.Api.Endpoints.Access;
using EduQuest.Api.Endpoints.Billing;
using EduQuest.Api.Endpoints.Core;
using EduQuest.Api.Endpoints.Governance;
using EduQuest.Api.Endpoints.Health;
using EduQuest.Api.Endpoints.Identity;
using EduQuest.Api.Middleware;
using EduQuest.Application;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.Observability;
using EduQuest.Infrastructure.Security;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider((_, options) =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddEduQuestApplication();
builder.Services.AddEduQuestInfrastructure(builder.Configuration);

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

// Exact edge middleware order: Proxy -> 0b Correlation -> 1 Exceptions -> 2 Cloudflare JWT/IP -> 3 Session Revocation
app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<UnderstandableExceptionMiddleware>();
app.UseMiddleware<CloudflareRealIpAndJwtMiddleware>();
app.UseMiddleware<SessionRevocationValidationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthEndpoints();
app.MapGoogleAuthEndpoints();
app.MapSessionEndpoints();
app.MapAuditEndpoints();
app.MapSafeRestoreEndpoints();
app.MapSectionVisibilityEndpoints();
app.MapDepartmentEndpoints();
app.MapEmployeeEndpoints();
app.MapServiceEndpoints();
app.MapServiceAccountEndpoints();
app.MapAccessAssignmentEndpoints();
app.MapSubscriptionEndpoints();
app.MapPaymentEndpoints();

await app.RunAsync();

// Enables WebApplicationFactory<Program> in Slice 1+ Testcontainers integration tests.
public partial class Program;
