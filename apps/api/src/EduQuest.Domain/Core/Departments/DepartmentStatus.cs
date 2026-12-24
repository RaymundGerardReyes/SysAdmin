using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Core.Departments;

public enum DepartmentStatus
{
    Active = 1,
    Inactive = 2,
    Archived = 3
}

public sealed partial record DepartmentBusinessId
{
    [GeneratedRegex("^DEPT-[A-Z0-9]{2,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private DepartmentBusinessId(string value) => Value = value;

    public static DepartmentBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("DEPARTMENT_BUSINESS_ID_REQUIRED", "Department business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "DEPARTMENT_BUSINESS_ID_INVALID",
                "Department business ID must follow the DEPT-<ALPHANUMERIC> format (e.g., DEPT-FIN01).");
        }

        return new DepartmentBusinessId(normalized);
    }

    public static DepartmentBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("DEPARTMENT_SEQUENCE_INVALID", "Department sequence value must be positive.");
        }

        return Create($"DEPT-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}

public sealed class DepartmentMustBeActiveRule(DepartmentStatus status, string operation) : IBusinessRule
{
    public string Code => "DEPARTMENT_NOT_ACTIVE";

    public string Message =>
        $"Cannot perform '{operation}' because the department status is '{status}' instead of Active.";

    public bool IsBroken() => status != DepartmentStatus.Active;
}

public sealed record DepartmentCreatedDomainEvent(
    Guid DepartmentId,
    string DepartmentBusinessId,
    string Name,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
