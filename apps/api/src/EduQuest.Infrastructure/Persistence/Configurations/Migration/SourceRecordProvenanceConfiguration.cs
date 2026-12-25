using EduQuest.Domain.Migration.Rehearsals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Migration;

public sealed class SourceRecordProvenanceConfiguration : IEntityTypeConfiguration<SourceRecordProvenance>
{
    public void Configure(EntityTypeBuilder<SourceRecordProvenance> builder)
    {
        builder.ToTable("source_record_provenances", "migration");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.MigrationRunId).HasColumnName("migration_run_id").IsRequired();
        builder.Property(x => x.SourceSheetName).HasColumnName("source_sheet_name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.SourceRowNumber).HasColumnName("source_row_number").IsRequired();
        builder.Property(x => x.SourceRowHash).HasColumnName("source_row_hash").HasMaxLength(128).IsRequired();
        builder.Property(x => x.TargetEntityType).HasColumnName("target_entity_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.TargetBusinessId).HasColumnName("target_business_id").HasMaxLength(300).IsRequired();
        builder.Property(x => x.CapturedAtUtc).HasColumnName("captured_at_utc").IsRequired();

        builder.HasOne<MigrationRun>()
            .WithMany()
            .HasForeignKey(x => x.MigrationRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.MigrationRunId, x.SourceSheetName, x.SourceRowNumber })
            .HasDatabaseName("ix_source_record_provenances_run_sheet_row");
    }
}
