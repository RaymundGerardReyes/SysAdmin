using EduQuest.Domain.Migration.Quality;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Migration;

public sealed class DataQualityExceptionConfiguration : IEntityTypeConfiguration<DataQualityException>
{
    public void Configure(EntityTypeBuilder<DataQualityException> builder)
    {
        builder.ToTable("data_quality_exceptions", "migration");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.MigrationRunId).HasColumnName("migration_run_id");
        builder.Property(x => x.RuleCode).HasColumnName("rule_code").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Severity).HasColumnName("severity").HasMaxLength(32).IsRequired();
        builder.Property(x => x.SourceSheetName).HasColumnName("source_sheet_name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.SourceRowNumber).HasColumnName("source_row_number").IsRequired();
        builder.Property(x => x.SourceBusinessKey).HasColumnName("source_business_key").HasMaxLength(128);
        builder.Property(x => x.FieldName).HasColumnName("field_name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000).IsRequired();
        builder.Property(x => x.IsBlocking).HasColumnName("is_blocking").IsRequired();
        builder.Property(x => x.Disposition).HasColumnName("disposition").HasConversion<int>().IsRequired();
        builder.Property(x => x.ResolutionNotes).HasColumnName("resolution_notes").HasMaxLength(500);
        builder.Property(x => x.ResolvedByActorId).HasColumnName("resolved_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.ResolvedAtUtc).HasColumnName("resolved_at_utc");

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => new { x.IsBlocking, x.Disposition }).HasDatabaseName("ix_data_quality_exceptions_blocking");
        builder.HasIndex(x => new { x.MigrationRunId, x.Id }).HasDatabaseName("ix_data_quality_exceptions_run_cursor");
    }
}
