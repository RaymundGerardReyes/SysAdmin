using System.Security.Cryptography;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.ZohoBigin;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.UnitTests;

public sealed class ZohoBiginDomainAndOAuthUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    private sealed class StaticVault(string secret) : ISecretVaultResolver
    {
        public Task<string> ResolveSecretAsync(CredentialVaultReference vaultReference, CancellationToken ct) =>
            Task.FromResult(secret);
    }

    private sealed class DummyFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    private static ProtectedTokenBlob MakeBlob(byte seed = 1) =>
        ProtectedTokenBlob.Create([seed, 2, 3, 4], Enumerable.Repeat(seed, 12).ToArray(), Enumerable.Repeat(seed, 16).ToArray(), 1);

    [Theory] // UT-001 .. UT-008
    [InlineData(ZohoBiginDataCenter.Us, "https://accounts.zoho.com", "https://www.zohoapis.com/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Eu, "https://accounts.zoho.eu", "https://www.zohoapis.eu/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Au, "https://accounts.zoho.com.au", "https://www.zohoapis.com.au/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.In, "https://accounts.zoho.in", "https://www.zohoapis.in/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Cn, "https://accounts.zoho.com.cn", "https://www.zohoapis.com.cn/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Jp, "https://accounts.zoho.jp", "https://www.zohoapis.jp/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Sa, "https://accounts.zoho.sa", "https://www.zohoapis.sa/bigin/v2")]
    [InlineData(ZohoBiginDataCenter.Ca, "https://accounts.zohocloud.ca", "https://www.zohoapis.ca/bigin/v2")]
    public void UT001_008_RegionEndpoints_ResolvesAllEightDataCenters(ZohoBiginDataCenter dc, string accountsUrl, string apiUrl)
    {
        var ep = ZohoBiginRegionEndpoints.Resolve(dc);
        Assert.Equal(accountsUrl, ep.AccountsBaseUrl);
        Assert.Equal(apiUrl, ep.ApiBaseUrl);
    }

    [Fact]
    public void UT009_TryParse_RejectsBlankAndUnknownValues_DefaultsToUs()
    {
        Assert.False(ZohoBiginRegionEndpoints.TryParse("", out var dc1));
        Assert.Equal(ZohoBiginDataCenter.Us, dc1);
        Assert.False(ZohoBiginRegionEndpoints.TryParse("Mars", out var dc2));
        Assert.Equal(ZohoBiginDataCenter.Us, dc2);
        Assert.True(ZohoBiginRegionEndpoints.TryParse("eu", out var dc3));
        Assert.Equal(ZohoBiginDataCenter.Eu, dc3);
    }

    [Fact]
    public void UT010_ConnectionCreate_RejectsEmptyIdOrUserId()
    {
        Assert.Throws<DomainException>(() => ZohoBiginConnection.Create(Guid.Empty, Guid.NewGuid(), ZohoBiginDataCenter.Us, "s", MakeBlob(), Now.AddHours(1), MakeBlob(2), Now));
        Assert.Throws<DomainException>(() => ZohoBiginConnection.Create(Guid.NewGuid(), Guid.Empty, ZohoBiginDataCenter.Us, "s", MakeBlob(), Now.AddHours(1), MakeBlob(2), Now));
    }

    [Fact]
    public void UT011_ConnectionReconnect_PreservesExistingRefreshTokenWhenOmitted()
    {
        var conn = ZohoBiginConnection.Create(Guid.NewGuid(), Guid.NewGuid(), ZohoBiginDataCenter.Us, "s1", MakeBlob(1), Now.AddHours(1), MakeBlob(9), Now);
        conn.Reconnect(Guid.NewGuid(), ZohoBiginDataCenter.Eu, "s2", MakeBlob(3), Now.AddHours(2), null, Now.AddMinutes(5));
        Assert.Equal(ZohoBiginDataCenter.Eu, conn.DataCenter);
        Assert.NotNull(conn.GetRefreshTokenBlob());
        Assert.Equal(9, conn.GetRefreshTokenBlob()!.Ciphertext[0]);
    }

    [Fact]
    public void UT012_UpdateAccessToken_RotatesTokenAndRecoversFromSyncError()
    {
        var conn = ZohoBiginConnection.Create(Guid.NewGuid(), Guid.NewGuid(), ZohoBiginDataCenter.Us, "s1", MakeBlob(1), Now.AddHours(1), MakeBlob(2), Now);
        conn.RecordSyncFailure("ERR", "transient");
        Assert.Equal(ZohoBiginConnectionStatus.SyncError, conn.Status);
        conn.UpdateAccessToken(MakeBlob(7), Now.AddHours(2), Now.AddMinutes(10));
        Assert.Equal(ZohoBiginConnectionStatus.Connected, conn.Status);
        Assert.Equal(7, conn.GetAccessTokenBlob()!.Ciphertext[0]);
    }

    [Fact]
    public void UT013_RecordSyncFailure_TruncatesLongErrorCodeAndMessage()
    {
        var conn = ZohoBiginConnection.Create(Guid.NewGuid(), Guid.NewGuid(), ZohoBiginDataCenter.Us, "s1", MakeBlob(), Now.AddHours(1), MakeBlob(2), Now);
        conn.RecordSyncFailure(new string('X', 120), new string('Y', 700));
        Assert.Equal(80, conn.LastErrorCode!.Length);
        Assert.Equal(500, conn.LastErrorMessage!.Length);
        Assert.Equal(ZohoBiginConnectionStatus.SyncError, conn.Status);
    }

    [Fact]
    public void UT014_MarkNeedsReauthorization_ClearsAccessBlobAndSetsStatus()
    {
        var conn = ZohoBiginConnection.Create(Guid.NewGuid(), Guid.NewGuid(), ZohoBiginDataCenter.Us, "s1", MakeBlob(), Now.AddHours(1), MakeBlob(2), Now);
        conn.MarkNeedsReauthorization("OAUTH_SCOPE_MISMATCH", "Re-consent needed");
        Assert.Null(conn.GetAccessTokenBlob());
        Assert.NotNull(conn.GetRefreshTokenBlob());
        Assert.Equal(ZohoBiginConnectionStatus.NeedsReauthorization, conn.Status);
    }

    [Fact]
    public void UT015_Disconnect_WipesAllTokenBlobsAndStampsTimestamp()
    {
        var conn = ZohoBiginConnection.Create(Guid.NewGuid(), Guid.NewGuid(), ZohoBiginDataCenter.Us, "s1", MakeBlob(), Now.AddHours(1), MakeBlob(2), Now);
        conn.Disconnect(Now.AddMinutes(30));
        Assert.Null(conn.GetAccessTokenBlob());
        Assert.Null(conn.GetRefreshTokenBlob());
        Assert.Equal(ZohoBiginConnectionStatus.Disconnected, conn.Status);
        Assert.Equal(Now.AddMinutes(30), conn.DisconnectedAtUtc);
    }

    [Fact]
    public async Task UT016_TokenProtector_EncryptsAndDecryptsRoundTrip()
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var protector = new AesGcmZohoBiginTokenProtector(new StaticVault(key), Options.Create(new ZohoBiginOptions()));
        var connId = Guid.CreateVersion7();
        var blob = await protector.ProtectAsync(connId, "access", "secret-access-token", CancellationToken.None);
        var plain = await protector.UnprotectAsync(connId, "access", blob, CancellationToken.None);
        Assert.Equal("secret-access-token", plain);
    }

    [Fact]
    public async Task UT017_TokenProtector_RejectsWrongConnectionIdOrTokenKindAad()
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var protector = new AesGcmZohoBiginTokenProtector(new StaticVault(key), Options.Create(new ZohoBiginOptions()));
        var connId = Guid.CreateVersion7();
        var blob = await protector.ProtectAsync(connId, "access", "tok", CancellationToken.None);
        await Assert.ThrowsAsync<AuthenticationTagMismatchException>(() => protector.UnprotectAsync(Guid.CreateVersion7(), "access", blob, CancellationToken.None));
        await Assert.ThrowsAsync<AuthenticationTagMismatchException>(() => protector.UnprotectAsync(connId, "refresh", blob, CancellationToken.None));
    }

    [Fact]
    public async Task UT018_TokenProtector_RejectsInvalidKeyLength()
    {
        var badKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        var protector = new AesGcmZohoBiginTokenProtector(new StaticVault(badKey), Options.Create(new ZohoBiginOptions()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => protector.ProtectAsync(Guid.CreateVersion7(), "access", "tok", CancellationToken.None));
    }

    [Fact]
    public void UT019_BuildAuthorizeUrl_ContainsOfflineConsentReadScopesAndOmitsNotesWhenDisabled()
    {
        var svc = new ZohoBiginOAuthService(new DummyFactory(), new StaticVault("s"), Options.Create(new ZohoBiginOptions
        {
            Enabled = true, ClientId = "cid-1", RedirectUri = "http://localhost:3000/reporting/crm-intelligence", IncludeNotesModule = false
        }), TimeProvider.System);

        var res = svc.BuildAuthorizeUrl(ZohoBiginDataCenter.In, null);
        Assert.True(res.IsSuccess);
        Assert.StartsWith("https://accounts.zoho.in/oauth/v2/auth?", res.Value.AuthorizeUrl);
        Assert.Contains("access_type=offline", res.Value.AuthorizeUrl);
        Assert.Contains("prompt=consent", res.Value.AuthorizeUrl);
        Assert.DoesNotContain("notes.READ", res.Value.AuthorizeUrl, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UT020_BuildAuthorizeUrl_ReturnsErrorWhenDisabledOrRedirectUriMissing()
    {
        var disabled = new ZohoBiginOAuthService(new DummyFactory(), new StaticVault("s"), Options.Create(new ZohoBiginOptions { Enabled = false }), TimeProvider.System);
        Assert.Equal("ZBIGIN_DISABLED", disabled.BuildAuthorizeUrl(ZohoBiginDataCenter.Us, null).Error.Code);

        var noRedirect = new ZohoBiginOAuthService(new DummyFactory(), new StaticVault("s"), Options.Create(new ZohoBiginOptions { Enabled = true, ClientId = "cid" }), TimeProvider.System);
        Assert.Equal("ZBIGIN_REDIRECT_URI_MISSING", noRedirect.BuildAuthorizeUrl(ZohoBiginDataCenter.Us, null).Error.Code);
    }
}
