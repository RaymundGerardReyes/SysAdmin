using EduQuest.Domain.Integrations.GoogleChat;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<GoogleChatConnection> GoogleChatConnections => Set<GoogleChatConnection>();
}
