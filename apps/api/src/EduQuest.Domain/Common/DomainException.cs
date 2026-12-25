namespace EduQuest.Domain.Common;

public sealed class DomainException : Exception
{
    public DomainException(string code, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
    }

    public DomainException(IBusinessRule brokenRule)
        : this(brokenRule.Code, brokenRule.Message)
    {
    }

    public string Code { get; }
}
