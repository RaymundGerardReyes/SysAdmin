using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.AccessControl;

public sealed class Role : AuditableEntity<Guid>
{
    private Role(Guid id, string code, string name, string description)
        : base(id)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description.Trim();
    }

    private Role()
    {
        Code = string.Empty;
        Name = string.Empty;
        Description = string.Empty;
    }

    public string Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }

    public static Role Create(string code, string name, string description) =>
        new(Guid.CreateVersion7(), code, name, description);
}

public sealed class Permission : EntityBase<Guid>
{
    private Permission(Guid id, string code, string module, string description)
        : base(id)
    {
        Code = code.Trim();
        Module = module.Trim();
        Description = description.Trim();
    }

    private Permission()
    {
        Code = string.Empty;
        Module = string.Empty;
        Description = string.Empty;
    }

    /// <summary>Matches OperationName / CommandName / QueryName (e.g., "Identity.EmergencyDisableUser").</summary>
    public string Code { get; private set; }
    public string Module { get; private set; }
    public string Description { get; private set; }

    public static Permission Create(string code, string module, string description) =>
        new(Guid.CreateVersion7(), code, module, description);
}

public sealed class RolePermission
{
    public Guid RoleId { get; init; }
    public Guid PermissionId { get; init; }
}

public sealed class UserRole
{
    public Guid ApplicationUserId { get; init; }
    public Guid RoleId { get; init; }
    public DateTimeOffset AssignedAtUtc { get; init; }
}

public enum PolicyEffect
{
    Allow = 1,
    Deny = 2
}

/// <summary>
/// Scoped ABAC policy evaluated alongside RBAC by ResourcePolicyEvaluator.
/// Explicit Deny always overrides Allow.
/// </summary>
public sealed class ResourcePolicy : AuditableEntity<Guid>
{
    private ResourcePolicy(
        Guid id,
        Guid applicationUserId,
        string operationCode,
        string resourceType,
        string resourceIdPattern,
        PolicyEffect effect)
        : base(id)
    {
        ApplicationUserId = applicationUserId;
        OperationCode = operationCode.Trim();
        ResourceType = resourceType.Trim();
        ResourceIdPattern = resourceIdPattern.Trim();
        Effect = effect;
    }

    private ResourcePolicy()
    {
        OperationCode = string.Empty;
        ResourceType = string.Empty;
        ResourceIdPattern = string.Empty;
    }

    public Guid ApplicationUserId { get; private set; }
    public string OperationCode { get; private set; }
    public string ResourceType { get; private set; }
    public string ResourceIdPattern { get; private set; } // Exact ID or "*" wildcard
    public PolicyEffect Effect { get; private set; }

    public static ResourcePolicy Create(
        Guid applicationUserId,
        string operationCode,
        string resourceType,
        string resourceIdPattern,
        PolicyEffect effect) =>
        new(Guid.CreateVersion7(), applicationUserId, operationCode, resourceType, resourceIdPattern, effect);
}
