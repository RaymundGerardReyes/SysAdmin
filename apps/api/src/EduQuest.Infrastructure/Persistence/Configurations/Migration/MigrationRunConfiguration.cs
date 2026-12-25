using EduQuest.Domain.Migration.Rehearsals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Migration;

public sealed class MigrationRunConfiguration : IEntityTypeConfiguration<MigrationRun>
{
    public void Configure(EntityTypeBuilder<MigrationRun> builder)
    {
        builder.ToTable("migration_runs", "migration");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.WorkbookId).HasColumnName("workbook_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ManifestHash).HasColumnName("manifest_hash").HasMaxLength(128).IsRequired();
        builder.Property(x => x.IsDryRun).HasColumnName("is_dry_run").IsRequired();
        builder.Property(x => x.SourceRowCount).HasColumnName("source_row_count").IsRequired();
        builder.Property(x => x.StagedValidCount).HasColumnName("staged_valid_count").IsRequired();
        builder.Property(x => x.QuarantinedExceptionCount).HasColumnName("quarantined_exception_count").IsRequired();
        builder.Property(x => x.SkippedEmptyCount).HasColumnName("skipped_empty_count").IsRequired();
        builder.Property(x => x.UnresolvedBlockingCount).HasColumnName("unresolved_blocking_count").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.SummaryNotes).HasColumnName("summary_notes").HasMaxLength(1000).IsRequired();
        builder.Property(x => x.StartedAtUtc).HasColumnName("started_at_utc").IsRequired();
        builder.Property(x => x.CompletedAtUtc).HasColumnName("completed_at_utc").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => new { x.CompletedAtUtc, x.Id }).HasDatabaseName("ix_migration_runs_completed");
    }
}
