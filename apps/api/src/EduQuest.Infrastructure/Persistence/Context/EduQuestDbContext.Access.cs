using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Access.Services;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceAccount> ServiceAccounts => Set<ServiceAccount>();
    public DbSet<ServiceAccountPassword> ServiceAccountPasswords => Set<ServiceAccountPassword>();
    public DbSet<AccessAssignment> AccessAssignments => Set<AccessAssignment>();
    public DbSet<CredentialRelease> CredentialReleases => Set<CredentialRelease>();
}
