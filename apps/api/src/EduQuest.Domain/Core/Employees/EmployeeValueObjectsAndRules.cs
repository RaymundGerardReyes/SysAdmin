using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Core.Employees;

public enum EmploymentStatus
{
    Probationary = 1,
    Active = 2,
    OnLeave = 3,
    Resigned = 4,
    Terminated = 5,
    Inactive = 6
}

public enum DuplicateReviewStatus
{
    Clear = 0,
    PendingReview = 1,
    ConfirmedDistinct = 2,
    MergedDuplicate = 3
}

public sealed partial record EmployeeBusinessId
{
    [GeneratedRegex("^EMP-[A-Z0-9]{4,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private EmployeeBusinessId(string value) => Value = value;

    public static EmployeeBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("EMPLOYEE_BUSINESS_ID_REQUIRED", "Employee business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "EMPLOYEE_BUSINESS_ID_INVALID",
                "Employee business ID must follow the EMP-<ALPHANUMERIC> format (e.g., EMP-0042).");
        }

        return new EmployeeBusinessId(normalized);
    }

    public static EmployeeBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("EMPLOYEE_SEQUENCE_INVALID", "Employee sequence value must be positive.");
        }

        return Create($"EMP-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}

public sealed partial record EmailAddress
{
    [GeneratedRegex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    public string Value { get; }

    private EmailAddress(string normalized) => Value = normalized;

    public static EmailAddress Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("EMAIL_REQUIRED", "Email address is required.");
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length > 320 || !EmailPattern().IsMatch(normalized))
        {
            throw new DomainException("EMAIL_INVALID", "Email address format is invalid.");
        }

        return new EmailAddress(normalized);
    }

    public override string ToString() => Value;
}

public sealed partial record PersonName
{
    [GeneratedRegex("\\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex("[^a-z0-9]", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex NonAlphaNumRegex();

    public string FirstName { get; init; }
    public string? MiddleName { get; init; }
    public string LastName { get; init; }
    public string? Suffix { get; init; }

    /// <summary>Derived canonical full name: "First [M.] Last [Suffix]".</summary>
    public string DerivedFullName { get; init; }

    /// <summary>Normalized blocking key "LAST|FIRST" used by DuplicatePersonDomainPolicy.</summary>
    public string DuplicateBlockingKey { get; init; }

    private PersonName(
        string firstName,
        string? middleName,
        string lastName,
        string? suffix,
        string derivedFullName,
        string duplicateBlockingKey)
    {
        FirstName = firstName;
        MiddleName = middleName;
        LastName = lastName;
        Suffix = suffix;
        DerivedFullName = derivedFullName;
        DuplicateBlockingKey = duplicateBlockingKey;
    }

    // Parameterless constructor reserved for EF Core ComplexProperty materialization
    private PersonName()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
        DerivedFullName = string.Empty;
        DuplicateBlockingKey = string.Empty;
    }

    public static PersonName Create(string firstName, string? middleName, string lastName, string? suffix = null)
    {
        var cleanFirst = CleanSegment(firstName);
        var cleanLast = CleanSegment(lastName);

        if (string.IsNullOrWhiteSpace(cleanFirst))
        {
            throw new DomainException("PERSON_FIRST_NAME_REQUIRED", "Employee first name is required.");
        }

        if (string.IsNullOrWhiteSpace(cleanLast))
        {
            throw new DomainException("PERSON_LAST_NAME_REQUIRED", "Employee last name is required.");
        }

        var cleanMiddle = string.IsNullOrWhiteSpace(middleName) ? null : CleanSegment(middleName);
        var cleanSuffix = string.IsNullOrWhiteSpace(suffix) ? null : CleanSegment(suffix);

        var parts = new List<string>(4) { cleanFirst };
        if (!string.IsNullOrWhiteSpace(cleanMiddle))
        {
            parts.Add($"{char.ToUpperInvariant(cleanMiddle[0])}.");
        }

        parts.Add(cleanLast);
        if (!string.IsNullOrWhiteSpace(cleanSuffix))
        {
            parts.Add(cleanSuffix);
        }

        var derived = string.Join(' ', parts);
        var key = $"{NormalizeKeyPart(cleanLast)}|{NormalizeKeyPart(cleanFirst)}";

        return new PersonName(cleanFirst, cleanMiddle, cleanLast, cleanSuffix, derived, key);
    }

    private static string CleanSegment(string raw) => MultiSpaceRegex().Replace(raw.Trim(), " ");

    private static string NormalizeKeyPart(string value) =>
        NonAlphaNumRegex().Replace(value.ToLowerInvariant(), string.Empty);
}

public sealed class EmploymentEndDateAfterStartDateRule(DateOnly startDate, DateOnly? endDate) : IBusinessRule
{
    public string Code => "EMPLOYMENT_END_DATE_BEFORE_START_DATE";

    public string Message =>
        "Employment end date must be on or after the employment start date.";

    public bool IsBroken() => endDate.HasValue && endDate.Value < startDate;
}

public sealed record EmployeeStatusChangedDomainEvent(
    Guid EmployeeId,
    string EmployeeBusinessId,
    string PreviousStatus,
    string NewStatus,
    bool RequiresOffboardingReview,
    string? Reason,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
