using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Integrations;

public sealed class GoogleChatConnectionRepository(EduQuestDbContext dbContext)
    : IGoogleChatConnectionRepository
{
    public Task<GoogleChatConnection?> GetByUserIdAsync(Guid applicationUserId, CancellationToken ct) =>
        dbContext.GoogleChatConnections.FirstOrDefaultAsync(c => c.ApplicationUserId == applicationUserId, ct);

    public Task AddAsync(GoogleChatConnection connection, CancellationToken ct) =>
        dbContext.GoogleChatConnections.AddAsync(connection, ct).AsTask();

    public Task SaveChangesDirectAsync(CancellationToken ct) =>
        dbContext.SaveChangesAsync(ct);
}
