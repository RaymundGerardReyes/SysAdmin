using FluentValidation;

namespace EduQuest.Application.Features.Access;

/// <summary>
/// A plaintext password in transit. Commands must mark it [JsonIgnore]: the idempotency store keeps an
/// unsalted hash of the serialized command, which would make a weak password guessable.
/// </summary>
public sealed class AccountPasswordInput(string value)
{
    public string Value { get; } = value;

    public static AccountPasswordInput? FromRequest(string? raw) =>
        string.IsNullOrEmpty(raw) ? null : new AccountPasswordInput(raw);

    public override string ToString() => "[REDACTED]";
}

public sealed class AccountPasswordInputValidator : AbstractValidator<AccountPasswordInput>
{
    public AccountPasswordInputValidator()
    {
        RuleFor(x => x.Value)
            .Must(v => !string.IsNullOrWhiteSpace(v) && v.Length <= 256 && !v.Any(char.IsControl))
            .WithName("Password")
            .WithMessage("Password must be 1 to 256 characters and cannot be only spaces.");
    }
}
