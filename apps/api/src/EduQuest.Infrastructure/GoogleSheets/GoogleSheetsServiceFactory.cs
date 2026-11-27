using System.Net;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleSheets;

public sealed class GoogleSheetsServiceFactory(
    IOptions<GoogleSheetsOptions> options,
    ILogger<GoogleSheetsServiceFactory> logger)
{
    public bool IsConfigured => options.Value.HasCredentialsConfigured;

    public Task<SheetsService> CreateReadOnlyServiceAsync(CancellationToken ct) =>
        CreateServiceAsync(SheetsService.Scope.SpreadsheetsReadonly, ct);

    public Task<SheetsService> CreateReadWriteServiceAsync(CancellationToken ct) =>
        CreateServiceAsync(SheetsService.Scope.Spreadsheets, ct);

    public async Task<T> ExecuteWithRetryAsync<T>(
        string operationName,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct)
    {
        var maxAttempts = Math.Clamp(options.Value.MaxRetryAttempts, 1, 5);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await action(ct);
            }
            catch (GoogleApiException ex) when (attempt < maxAttempts && IsTransient(ex.HttpStatusCode))
            {
                var delay = TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt - 1));
                logger.LogWarning(
                    ex,
                    "Transient Google Sheets API error ({StatusCode}) on {Operation}; retrying attempt {NextAttempt}/{MaxAttempts} after {DelayMs}ms.",
                    (int)ex.HttpStatusCode,
                    operationName,
                    attempt + 1,
                    maxAttempts,
                    delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
            catch (HttpRequestException ex) when (attempt < maxAttempts)
            {
                var delay = TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt - 1));
                logger.LogWarning(
                    ex,
                    "Transient HTTP transport error on {Operation}; retrying attempt {NextAttempt}/{MaxAttempts} after {DelayMs}ms.",
                    operationName,
                    attempt + 1,
                    maxAttempts,
                    delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
        }
    }

    private async Task<SheetsService> CreateServiceAsync(string scope, CancellationToken ct)
    {
        var cfg = options.Value;
        GoogleCredential credential;

        if (!string.IsNullOrWhiteSpace(cfg.ServiceAccountJson))
        {
            credential = CredentialFactory
                .FromJson<ServiceAccountCredential>(cfg.ServiceAccountJson)
                .ToGoogleCredential()
                .CreateScoped(scope);
        }
        else if (!string.IsNullOrWhiteSpace(cfg.ServiceAccountJsonPath))
        {
            var json = await File.ReadAllTextAsync(cfg.ServiceAccountJsonPath, ct);
            credential = CredentialFactory
                .FromJson<ServiceAccountCredential>(json)
                .ToGoogleCredential()
                .CreateScoped(scope);
        }
        else if (cfg.UseApplicationDefaultCredentials)
        {
            credential = (await GoogleCredential.GetApplicationDefaultAsync(ct))
                .CreateScoped(scope);
        }
        else
        {
            throw new InvalidOperationException(
                "Google Sheets credentials are not configured. Set Integrations:GoogleSheets:ServiceAccountJson, ServiceAccountJsonPath, or UseApplicationDefaultCredentials.");
        }

        var service = new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = string.IsNullOrWhiteSpace(cfg.ApplicationName)
                ? "EduQuest-SysAdmin"
                : cfg.ApplicationName
        });

        service.HttpClient.Timeout = TimeSpan.FromSeconds(Math.Clamp(cfg.RequestTimeoutSeconds, 5, 120));
        return service;
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;
}
