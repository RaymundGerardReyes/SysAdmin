namespace EduQuest.Infrastructure.GoogleSheets;

public sealed class GoogleSheetsOptions
{
    public const string SectionName = "Integrations:GoogleSheets";

    public string ApplicationName { get; set; } = "EduQuest-SysAdmin";
    public string? ServiceAccountJson { get; set; }
    public string? ServiceAccountJsonPath { get; set; }
    public bool UseApplicationDefaultCredentials { get; set; }
    public string? LoginRegistrySpreadsheetId { get; set; }
    public string LoginRegistryTabName { get; set; } = "LoginRegistry";
    public string? ReportingSpreadsheetId { get; set; }
    public int MaxRetryAttempts { get; set; } = 3;
    public int RequestTimeoutSeconds { get; set; } = 30;

    public bool HasCredentialsConfigured =>
        !string.IsNullOrWhiteSpace(ServiceAccountJson) ||
        !string.IsNullOrWhiteSpace(ServiceAccountJsonPath) ||
        UseApplicationDefaultCredentials;
}
