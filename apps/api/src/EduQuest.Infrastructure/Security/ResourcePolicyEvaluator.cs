using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Security;

public enum ResourcePolicyOutcome
{
    NotApplicable = 0,
    ExplicitAllow = 1,
    ExplicitDeny = 2
}

public sealed class ResourcePolicyEvaluator(EduQuestDbContext dbContext)
{
    public async Task<ResourcePolicyOutcome> EvaluateAsync(
        Guid applicationUserId,
        string operationName,
        string? targetEntityType,
        string? targetEntityId,
        CancellationToken ct)
    {
        var hasTargetType = !string.IsNullOrWhiteSpace(targetEntityType);

        var policies = await dbContext.ResourcePolicies
            .AsNoTracking()
            .Where(p =>
                p.ApplicationUserId == applicationUserId &&
                (p.OperationCode == operationName || p.OperationCode == "*") &&
                (p.ResourceType == "*" || (hasTargetType && p.ResourceType == targetEntityType)))
            .ToListAsync(ct);

        var matching = policies
            .Where(p =>
                p.ResourceIdPattern == "*" ||
                (!string.IsNullOrWhiteSpace(targetEntityId) &&
                 string.Equals(p.ResourceIdPattern, targetEntityId, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        // Explicit Deny always takes precedence over Explicit Allow and RBAC grants.
        if (matching.Any(p => p.Effect == PolicyEffect.Deny))
        {
            return ResourcePolicyOutcome.ExplicitDeny;
        }

        return matching.Any(p => p.Effect == PolicyEffect.Allow)
            ? ResourcePolicyOutcome.ExplicitAllow
            : ResourcePolicyOutcome.NotApplicable;
    }
}
