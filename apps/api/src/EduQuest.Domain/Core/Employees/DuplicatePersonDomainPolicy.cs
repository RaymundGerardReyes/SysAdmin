namespace EduQuest.Domain.Core.Employees;

public enum DuplicateMatchSeverity
{
    None = 0,
    PotentialNameCollision = 1,
    ExactEmailCollision = 2
}

public sealed record DuplicatePersonCandidate(
    Guid EmployeeId,
    string EmployeeBusinessId,
    string DerivedFullName,
    string Email,
    string DuplicateBlockingKey,
    EmploymentStatus Status);

public sealed record DuplicatePersonEvaluation(
    DuplicateMatchSeverity Severity,
    IReadOnlyList<DuplicatePersonCandidate> Matches)
{
    public bool HasHardBlock => Severity == DuplicateMatchSeverity.ExactEmailCollision;
    public bool RequiresReview => Severity == DuplicateMatchSeverity.PotentialNameCollision;
}

public static class DuplicatePersonDomainPolicy
{
    public static DuplicatePersonEvaluation Evaluate(
        PersonName incomingName,
        EmailAddress incomingEmail,
        IEnumerable<DuplicatePersonCandidate> existingCandidates)
    {
        var candidates = existingCandidates.ToArray();

        var emailMatches = candidates
            .Where(c => string.Equals(c.Email, incomingEmail.Value, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (emailMatches.Length > 0)
        {
            return new DuplicatePersonEvaluation(DuplicateMatchSeverity.ExactEmailCollision, emailMatches);
        }

        var nameMatches = candidates
            .Where(c => string.Equals(c.DuplicateBlockingKey, incomingName.DuplicateBlockingKey, StringComparison.Ordinal))
            .ToArray();

        if (nameMatches.Length > 0)
        {
            return new DuplicatePersonEvaluation(DuplicateMatchSeverity.PotentialNameCollision, nameMatches);
        }

        return new DuplicatePersonEvaluation(DuplicateMatchSeverity.None, []);
    }
}
