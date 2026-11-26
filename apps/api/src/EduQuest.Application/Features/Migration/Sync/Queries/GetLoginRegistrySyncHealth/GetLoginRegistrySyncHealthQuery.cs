using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Sheets;

namespace EduQuest.Application.Features.Migration.Sync.Queries.GetLoginRegistrySyncHealth;

public sealed record GetLoginRegistrySyncHealthQuery : IQuery<LoginRegistrySyncHealthDto>
{
    public string QueryName => "Migration.GetLoginRegistrySyncHealth";
    public string? TargetEntityType => "LoginRegistrySync";
}
