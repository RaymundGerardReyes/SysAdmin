using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.ZohoBigin;

/// <summary>
/// Single-flight access token manager for the org-wide Zoho Bigin connection.
/// Decrypts stored AES-256-GCM tokens and refreshes proactively 5 minutes before the 1-hour expiry.
/// </summary>
public sealed class ZohoBiginTokenManager(
    EduQuestDbContext dbContext,
    IZohoBiginTokenProtector tokenProtector,
    IZohoBiginOAuthService oauthService,
    TimeProvider timeProvider)
{
    private static readonly SemaphoreSlim RefreshGate = new(1, 1);

    public async Task<Result<(ZohoBiginDataCenter DataCenter, string AccessToken, bool IsPaidEdition)>> GetValidAccessTokenAsync(
        bool forceRefresh,
        CancellationToken ct)
    {
        var conn = await dbContext.ZohoBiginConnections
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);

        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
            return Error.NotFound("ZBIGIN_NOT_CONNECTED", "Zoho Bigin API Gateway is not connected.");

        if (conn.Status == ZohoBiginConnectionStatus.NeedsReauthorization)
            return Error.Unauthorized("ZBIGIN_REAUTH_REQUIRED", conn.LastErrorMessage ?? "Zoho Bigin OAuth token requires re-authorization.");

        var utcNow = timeProvider.GetUtcNow();
        var isPaid = !string.Equals(conn.LicenseEdition, "Free", StringComparison.OrdinalIgnoreCase);
        var accessBlob = conn.GetAccessTokenBlob();

        if (!forceRefresh && accessBlob is not null && conn.AccessTokenExpiresAtUtc.HasValue
            && conn.AccessTokenExpiresAtUtc.Value > utcNow.AddMinutes(5))
        {
            var plain = await tokenProtector.UnprotectAsync(conn.Id, "access", accessBlob, ct);
            return (conn.DataCenter, plain, isPaid);
        }

        await RefreshGate.WaitAsync(ct);
        try
        {
            await dbContext.Entry(conn).ReloadAsync(ct);
            utcNow = timeProvider.GetUtcNow();
            accessBlob = conn.GetAccessTokenBlob();
            if (!forceRefresh && accessBlob is not null && conn.AccessTokenExpiresAtUtc.HasValue
                && conn.AccessTokenExpiresAtUtc.Value > utcNow.AddMinutes(5))
            {
                var plain = await tokenProtector.UnprotectAsync(conn.Id, "access", accessBlob, ct);
                return (conn.DataCenter, plain, isPaid);
            }

            var refreshBlob = conn.GetRefreshTokenBlob();
            if (refreshBlob is null)
            {
                conn.MarkNeedsReauthorization("ZBIGIN_REFRESH_MISSING", "Stored refresh token is missing. Reconnect Zoho Bigin.");
                await dbContext.SaveChangesAsync(ct);
                return Error.Unauthorized("ZBIGIN_REAUTH_REQUIRED", "Stored refresh token is missing. Reconnect Zoho Bigin.");
            }

            var refreshPlain = await tokenProtector.UnprotectAsync(conn.Id, "refresh", refreshBlob, ct);
            var refreshed = await oauthService.RefreshAccessTokenAsync(conn.DataCenter, refreshPlain, ct);
            if (refreshed.IsFailure)
            {
                if (refreshed.Error.Code == "ZBIGIN_OAUTH_ERROR")
                {
                    conn.MarkNeedsReauthorization(refreshed.Error.Code, refreshed.Error.Message);
                    await dbContext.SaveChangesAsync(ct);
                }
                return refreshed.Error;
            }

            var protectedAccess = await tokenProtector.ProtectAsync(conn.Id, "access", refreshed.Value.AccessToken, ct);
            conn.UpdateAccessToken(protectedAccess, refreshed.Value.AccessTokenExpiresAtUtc, utcNow);
            await dbContext.SaveChangesAsync(ct);
            return (conn.DataCenter, refreshed.Value.AccessToken, isPaid);
        }
        finally
        {
            RefreshGate.Release();
        }
    }
}
