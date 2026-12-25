using EduQuest.Domain.Reporting.CrmDistribution;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

public sealed class CrmAutoSendScheduleConfiguration : IEntityTypeConfiguration<CrmAutoSendSchedule>
{
    public void Configure(EntityTypeBuilder<CrmAutoSendSchedule> b)
    {
        b.ToTable("crm_autosend_schedules", "reporting");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.ScheduleBusinessId).HasColumnName("schedule_business_id").HasMaxLength(32).IsRequired();
        b.HasIndex(x => x.ScheduleBusinessId).IsUnique();
        b.Property(x => x.OwnerApplicationUserId).HasColumnName("owner_application_user_id").IsRequired();
        b.HasIndex(x => new { x.Status, x.NextRunAtUtc });
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        b.Property(x => x.PurposeSummary).HasColumnName("purpose_summary").HasMaxLength(320).IsRequired();
        b.Property(x => x.ReportKind).HasColumnName("report_kind").IsRequired();
        b.Property(x => x.SourceKind).HasColumnName("source_kind").IsRequired();
        b.Property(x => x.StagedFileName).HasColumnName("staged_file_name").HasMaxLength(260);
        b.Property(x => x.StagedFileBytes).HasColumnName("staged_file_bytes");
        b.Property(x => x.StagedScheduleFileName).HasColumnName("staged_schedule_file_name").HasMaxLength(260);
        b.Property(x => x.StagedScheduleFileBytes).HasColumnName("staged_schedule_file_bytes");
        b.Property(x => x.GoogleSheetId).HasColumnName("google_sheet_id").HasMaxLength(160);
        b.Property(x => x.GoogleSheetTabName).HasColumnName("google_sheet_tab_name").HasMaxLength(160);
        b.Property(x => x.FilterSnapshotJson).HasColumnName("filter_snapshot_json").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.FormatListCsv).HasColumnName("format_list_csv").HasMaxLength(64).IsRequired();
        b.Property(x => x.VisibilityMode).HasColumnName("visibility_mode").IsRequired();
        b.Property(x => x.TargetSpaceName).HasColumnName("target_space_name").HasMaxLength(160);
        b.Property(x => x.AuthorizedViewerEmailsJson).HasColumnName("authorized_viewer_emails_json").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.SelfScopePerRecipientDm).HasColumnName("self_scope_per_recipient_dm").IsRequired();
        b.Property(x => x.CoverMessageTemplate).HasColumnName("cover_message_template").HasMaxLength(2000);
        b.Property(x => x.Cadence).HasColumnName("cadence").IsRequired();
        b.Property(x => x.DaysOfWeekMask).HasColumnName("days_of_week_mask").IsRequired();
        b.Property(x => x.LocalSendTime).HasColumnName("local_send_time").IsRequired();
        b.Property(x => x.IanaTimeZone).HasColumnName("iana_time_zone").HasMaxLength(80).IsRequired();
        b.Property(x => x.EffectiveFromDate).HasColumnName("effective_from_date").IsRequired();
        b.Property(x => x.EffectiveUntilDate).HasColumnName("effective_until_date");
        b.Property(x => x.RollingWindowDays).HasColumnName("rolling_window_days").IsRequired();
        b.Property(x => x.RetentionDays).HasColumnName("retention_days").IsRequired();
        b.Property(x => x.NextRunAtUtc).HasColumnName("next_run_at_utc");
        b.Property(x => x.LastRunAtUtc).HasColumnName("last_run_at_utc");
        b.Property(x => x.LastRunStatus).HasColumnName("last_run_status").HasMaxLength(240);
        b.Property(x => x.Status).HasColumnName("status").IsRequired();
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        b.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(256).IsRequired();
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        b.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(256).IsRequired();
    }
}

public sealed class CrmReportDeliveryConfiguration : IEntityTypeConfiguration<CrmReportDelivery>
{
    public void Configure(EntityTypeBuilder<CrmReportDelivery> b)
    {
        b.ToTable("crm_report_deliveries", "reporting");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.DeliveryBusinessId).HasColumnName("delivery_business_id").HasMaxLength(32).IsRequired();
        b.HasIndex(x => x.DeliveryBusinessId).IsUnique();
        b.Property(x => x.ScheduleId).HasColumnName("schedule_id");
        b.HasIndex(x => x.ScheduleId);
        b.Property(x => x.OwnerApplicationUserId).HasColumnName("owner_application_user_id").IsRequired();
        b.Property(x => x.SenderDisplayName).HasColumnName("sender_display_name").HasMaxLength(200).IsRequired();
        b.Property(x => x.SenderEmail).HasColumnName("sender_email").HasMaxLength(256).IsRequired();
        b.Property(x => x.ReportKind).HasColumnName("report_kind").IsRequired();
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(220).IsRequired();
        b.Property(x => x.PurposeSummary).HasColumnName("purpose_summary").HasMaxLength(320).IsRequired();
        b.Property(x => x.WindowLabel).HasColumnName("window_label").HasMaxLength(120).IsRequired();
        b.Property(x => x.IncludedActorsJson).HasColumnName("included_actors_json").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.VisibilityMode).HasColumnName("visibility_mode").IsRequired();
        b.Property(x => x.TargetSpaceName).HasColumnName("target_space_name").HasMaxLength(160);
        b.Property(x => x.CoverMessage).HasColumnName("cover_message").HasMaxLength(2000);
        b.Property(x => x.SelfScopePerRecipientDm).HasColumnName("self_scope_per_recipient_dm").IsRequired();
        b.Property(x => x.GoogleChatMessageName).HasColumnName("google_chat_message_name").HasMaxLength(260);
        b.Property(x => x.DeliveryStatus).HasColumnName("delivery_status").IsRequired();
        b.Property(x => x.FailureDetail).HasColumnName("failure_detail").HasMaxLength(500);
        b.Property(x => x.ReportSummaryJson).HasColumnName("report_summary_json").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.PrimaryFileName).HasColumnName("primary_file_name").HasMaxLength(260).IsRequired();
        b.Property(x => x.PrimaryContentType).HasColumnName("primary_content_type").HasMaxLength(160).IsRequired();
        b.Property(x => x.PrimaryFileBytes).HasColumnName("primary_file_bytes");
        b.Property(x => x.PrimaryFileSha256).HasColumnName("primary_file_sha256").HasMaxLength(64).IsRequired();
        b.Property(x => x.AdditionalArtifactsJson).HasColumnName("additional_artifacts_json").HasColumnType("jsonb");
        b.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        b.HasIndex(x => x.ExpiresAtUtc);
        b.Property(x => x.PayloadPrunedAtUtc).HasColumnName("payload_pruned_at_utc");
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        b.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(256).IsRequired();
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        b.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(256).IsRequired();

        b.HasMany(x => x.ViewerGrants)
            .WithOne()
            .HasForeignKey(g => g.DeliveryId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.ViewerGrants).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class CrmReportViewerGrantConfiguration : IEntityTypeConfiguration<CrmReportViewerGrant>
{
    public void Configure(EntityTypeBuilder<CrmReportViewerGrant> b)
    {
        b.ToTable("crm_report_viewer_grants", "reporting");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.DeliveryId).HasColumnName("delivery_id").IsRequired();
        b.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(256).IsRequired();
        b.HasIndex(x => new { x.DeliveryId, x.NormalizedEmail }).IsUnique();
        b.Property(x => x.DmSpaceName).HasColumnName("dm_space_name").HasMaxLength(160);
        b.Property(x => x.DmMessageName).HasColumnName("dm_message_name").HasMaxLength(260);
        b.Property(x => x.DeliveryStatus).HasColumnName("delivery_status").HasMaxLength(64).IsRequired();
        b.Property(x => x.FirstViewedAtUtc).HasColumnName("first_viewed_at_utc");
        b.Property(x => x.LastDownloadedAtUtc).HasColumnName("last_downloaded_at_utc");
        b.Property(x => x.DownloadCount).HasColumnName("download_count").IsRequired();
    }
}
