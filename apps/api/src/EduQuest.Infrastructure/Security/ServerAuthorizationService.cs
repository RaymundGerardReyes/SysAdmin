using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Security;

public sealed class ServerAuthorizationService(
    EduQuestDbContext dbContext,
    ICurrentActorContext actorContext,
    ResourcePolicyEvaluator resourcePolicyEvaluator,
    TimeProvider timeProvider)
    : IServerAuthorizationService
{
    private static readonly HashSet<string> PreSessionGoogleAuthCommands = new(StringComparer.Ordinal)
    {
        "Identity.BindFirstLoginGoogleIdentity",
        "Identity.CompleteGoogleLogin"
    };

    private static readonly HashSet<string> SelfAuthenticatedOperations = new(StringComparer.Ordinal)
    {
        "Identity.GetCurrentSession",
        "Identity.SignOutCurrentSession",
        "Access.GetCredentialReleaseStatus",
        "Access.RedeemCredentialRelease",
        "Integrations.GetGoogleChatConnectionStatus",
        "Integrations.ConnectGoogleChatInbox",
        "Integrations.DisconnectGoogleChatInbox",
        "Integrations.ListGoogleChatSpaces",
        "Integrations.ListGoogleChatMessages",
        "Integrations.SendGoogleChatMessage",
        "Integrations.MarkGoogleChatSpaceRead",
        "Reporting.ViewSharedCrmReport"
    };

    public async Task<AuthorizationDecision> AuthorizeAsync(AuthorizationRequest request, CancellationToken ct)
    {
        // Google OIDC login/first-bind endpoints execute before an ApplicationSession exists;
        // their security boundary is Cloudflare Access JWT + Google ID Token verification inside the handler.
        if (PreSessionGoogleAuthCommands.Contains(request.OperationName))
        {
            return AuthorizationDecision.Allow();
        }

        if (!actorContext.IsAuthenticated)
        {
            return AuthorizationDecision.Deny("AUTHZ_UNAUTHENTICATED", "Authentication is required.");
        }

        var user = await ResolveUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
        {
            return AuthorizationDecision.Deny("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
        }

        var eligibility = EffectiveLoginEligibilityPolicy.Evaluate(
            user.Status,
            user.RegistryDesiredStatus,
            user.EmploymentStanding);

        if (!eligibility.IsEligible)
        {
            return AuthorizationDecision.Deny(eligibility.DenialCode!, eligibility.DenialMessage!);
        }

        // Self-session read and self-sign-out are permitted for any active authenticated user.
        if (SelfAuthenticatedOperations.Contains(request.OperationName))
        {
            return AuthorizationDecision.Allow();
        }

        // 1. Evaluate scoped ABAC ResourcePolicy first so Explicit Deny always overrides RBAC.
        var abacOutcome = await resourcePolicyEvaluator.EvaluateAsync(
            user.Id,
            request.OperationName,
            request.TargetEntityType,
            request.TargetEntityId,
            ct);

        if (abacOutcome == ResourcePolicyOutcome.ExplicitDeny)
        {
            return AuthorizationDecision.Deny(
                "AUTHZ_RESOURCE_POLICY_DENY",
                "Access to this resource is explicitly denied by policy.");
        }

        if (abacOutcome == ResourcePolicyOutcome.ExplicitAllow)
        {
            return AuthorizationDecision.Allow();
        }

        // 2. Evaluate RBAC role -> permission grant from PostgreSQL (never trust client-asserted claims).
        var hasRbacPermission = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.ApplicationUserId == user.Id && (p.Code == request.OperationName || p.Code == "*")
            select p.Id).AnyAsync(ct);

        return hasRbacPermission
            ? AuthorizationDecision.Allow()
            : AuthorizationDecision.Deny(
                "AUTHZ_PERMISSION_REQUIRED",
                $"Missing required permission '{request.OperationName}'.");
    }

    private async Task<Domain.Identity.Users.ApplicationUser?> ResolveUserAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct)
    {
        if (sessionId.HasValue)
        {
            var utcNow = timeProvider.GetUtcNow();
            var userId = await dbContext.ApplicationSessions
                .AsNoTracking()
                .Where(s => s.Id == sessionId.Value && s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow)
                .Select(s => (Guid?)s.ApplicationUserId)
                .FirstOrDefaultAsync(ct);

            // Fail closed: an explicit SessionId that is missing, revoked, or expired must never fall back to actorId/email.
            if (!userId.HasValue)
            {
                return null;
            }

            return await dbContext.ApplicationUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        }

        if (Guid.TryParse(actorId, out var parsedUserId))
        {
            return await dbContext.ApplicationUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == parsedUserId, ct);
        }

        var normalized = actorId.Trim().ToLowerInvariant();
        return await dbContext.ApplicationUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
    }
}
