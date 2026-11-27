using EduQuest.Domain.Governance.SectionVisibility;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Governance;

public sealed class DocumentSectionVisibilityConfiguration : IEntityTypeConfiguration<DocumentSectionVisibility>
{
    public void Configure(EntityTypeBuilder<DocumentSectionVisibility> builder)
    {
        builder.ToTable("document_section_visibility", "governance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.DocumentKey).HasColumnName("document_key").HasMaxLength(128).IsRequired();
        builder.Property(x => x.SectionPath)
            .HasColumnName("section_path")
            .HasMaxLength(256)
            .HasConversion(v => v.Value, s => SectionHierarchyPath.Create(s))
            .IsRequired();
        builder.Property(x => x.HeadingTitle).HasColumnName("heading_title").HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsHidden).HasColumnName("is_hidden").IsRequired();
        builder.Property(x => x.HiddenReason).HasColumnName("hidden_reason").HasMaxLength(500);
        builder.Property(x => x.HiddenByActorId).HasColumnName("hidden_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.HiddenAtUtc).HasColumnName("hidden_at_utc");
        builder.Property(x => x.LastRestoredByActorId).HasColumnName("last_restored_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.LastRestoredAtUtc).HasColumnName("last_restored_at_utc");

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => new { x.DocumentKey, x.SectionPath })
            .IsUnique()
            .HasDatabaseName("ux_document_section_visibility_doc_path");

        builder.HasIndex(x => new { x.DocumentKey, x.IsHidden })
            .HasDatabaseName("ix_document_section_visibility_hidden")
            .HasFilter("is_hidden = true");
    }
}
