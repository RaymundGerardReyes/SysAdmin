using EduQuest.Domain.Migration.Contracts;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Domain.Migration.Sync;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<ContractRegistrySnapshot> ContractRegistrySnapshots => Set<ContractRegistrySnapshot>();
    public DbSet<DataQualityException> DataQualityExceptions => Set<DataQualityException>();
    public DbSet<MigrationRun> MigrationRuns => Set<MigrationRun>();
    public DbSet<SourceRecordProvenance> SourceRecordProvenances => Set<SourceRecordProvenance>();
    public DbSet<LoginRegistryShadowRow> LoginRegistryShadowRows => Set<LoginRegistryShadowRow>();
}
