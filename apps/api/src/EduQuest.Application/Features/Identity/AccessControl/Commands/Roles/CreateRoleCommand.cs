using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.AccessControl;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record CreateRoleCommand(
    string Code,
    string Name,
    string Description,
    string IdempotencyKey) : IControlledCommand<RoleCreatedDto>
{
    public string CommandName => "Identity.CreateRole";
    public string? TargetEntityType => nameof(Role);
}

public sealed record RoleCreatedDto(Guid Id, string Code, string Name, long RowVersion);

public sealed class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64).Matches(@"^[A-Z0-9_]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateRoleHandler(IAccessControlRepository accessControlRepository)
    : IControlledCommandHandler<CreateRoleCommand, RoleCreatedDto>
{
    public async Task<Result<RoleCreatedDto>> HandleAsync(CreateRoleCommand command, CancellationToken ct)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        if (await accessControlRepository.ExistsRoleByCodeAsync(normalizedCode, ct))
        {
            return Error.Conflict("ROLE_CODE_EXISTS", $"Role '{normalizedCode}' already exists.");
        }

        var role = Role.Create(normalizedCode, command.Name, command.Description);
        await accessControlRepository.AddRoleAsync(role, ct);
        return new RoleCreatedDto(role.Id, role.Code, role.Name, role.RowVersion);
    }
}
