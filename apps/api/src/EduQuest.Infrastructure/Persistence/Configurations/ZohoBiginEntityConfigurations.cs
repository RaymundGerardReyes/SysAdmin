using EduQuest.Domain.Integrations.ZohoBigin;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

public sealed class ZohoBiginConnectionConfiguration : IEntityTypeConfiguration<ZohoBiginConnection>
{
    public void Configure(EntityTypeBuilder<ZohoBiginConnection> b)
    {
        b.ToTable("zoho_bigin_connections", "integrations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.ConnectionKey).HasColumnName("connection_key").HasMaxLength(32).IsRequired();
        b.Property(x => x.DataCenter).HasColumnName("data_center").IsRequired();
        b.Property(x => x.OrgId).HasColumnName("org_id").HasMaxLength(64);
        b.Property(x => x.OrgName).HasColumnName("org_name").HasMaxLength(200);
        b.Property(x => x.OrgTimeZone).HasColumnName("org_time_zone").HasMaxLength(80).IsRequired();
        b.Property(x => x.LicenseEdition).HasColumnName("license_edition").HasMaxLength(80);
        b.Property(x => x.ConnectedByUserId).HasColumnName("connected_by_user_id").IsRequired();
        b.Property(x => x.ConnectedZohoUserId).HasColumnName("connected_zoho_user_id").HasMaxLength(64);
        b.Property(x => x.ConnectedZohoEmail).HasColumnName("connected_zoho_email").HasMaxLength(256);
        b.Property(x => x.ConnectedProfileName).HasColumnName("connected_profile_name").HasMaxLength(120);
        b.Property(x => x.IsAdminProfile).HasColumnName("is_admin_profile").IsRequired();
        b.Property(x => x.GrantedScopes).HasColumnName("granted_scopes").HasMaxLength(2000).IsRequired();
        b.Property(x => x.EncryptedAccessToken).HasColumnName("encrypted_access_token");
        b.Property(x => x.AccessTokenNonce).HasColumnName("access_token_nonce").HasMaxLength(12);
        b.Property(x => x.AccessTokenTag).HasColumnName("access_token_tag").HasMaxLength(16);
        b.Property(x => x.AccessTokenExpiresAtUtc).HasColumnName("access_token_expires_at_utc");
        b.Property(x => x.EncryptedRefreshToken).HasColumnName("encrypted_refresh_token");
        b.Property(x => x.RefreshTokenNonce).HasColumnName("refresh_token_nonce").HasMaxLength(12);
        b.Property(x => x.RefreshTokenTag).HasColumnName("refresh_token_tag").HasMaxLength(16);
        b.Property(x => x.KeyVersion).HasColumnName("key_version").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").IsRequired();
        b.Property(x => x.SupportsIfModifiedSince).HasColumnName("supports_if_modified_since").IsRequired();
        b.Property(x => x.DiscoveredSchemaJson).HasColumnName("discovered_schema_json").HasColumnType("jsonb");
        b.Property(x => x.LastPreflightAtUtc).HasColumnName("last_preflight_at_utc");
        b.Property(x => x.LastPreflightSummaryJson).HasColumnName("last_preflight_summary_json").HasColumnType("jsonb");
        b.Property(x => x.LastMetadataSyncAtUtc).HasColumnName("last_metadata_sync_at_utc");
        b.Property(x => x.LastActivitySyncAtUtc).HasColumnName("last_activity_sync_at_utc");
        b.Property(x => x.LastDeletedSyncAtUtc).HasColumnName("last_deleted_sync_at_utc");
        b.Property(x => x.LastCountReconcileAtUtc).HasColumnName("last_count_reconcile_at_utc");
        b.Property(x => x.LastSyncSummaryJson).HasColumnName("last_sync_summary_json").HasColumnType("jsonb");
        b.Property(x => x.LastErrorCode).HasColumnName("last_error_code").HasMaxLength(80);
        b.Property(x => x.LastErrorMessage).HasColumnName("last_error_message").HasMaxLength(500);
        b.Property(x => x.ConnectedAtUtc).HasColumnName("connected_at_utc").IsRequired();
        b.Property(x => x.LastRefreshedAtUtc).HasColumnName("last_refreshed_at_utc");
        b.Property(x => x.DisconnectedAtUtc).HasColumnName("disconnected_at_utc");
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        b.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        b.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);
        b.HasIndex(x => x.ConnectionKey).IsUnique().HasDatabaseName("ux_zoho_bigin_connections_key");
    }
}

public sealed class ZohoBiginParentCacheConfiguration : IEntityTypeConfiguration<ZohoBiginParentCacheRecord>
{
    public void Configure(EntityTypeBuilder<ZohoBiginParentCacheRecord> b)
    {
        b.ToTable("zoho_bigin_parent_cache", "integrations");
        b.HasKey(x => new { x.EntityKind, x.BiginRecordId });
        b.Property(x => x.EntityKind).HasColumnName("entity_kind").HasMaxLength(32).IsRequired();
        b.Property(x => x.BiginRecordId).HasColumnName("bigin_record_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(300).IsRequired();
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(256);
        b.Property(x => x.AccountId).HasColumnName("account_id").HasMaxLength(64);
        b.Property(x => x.AccountName).HasColumnName("account_name").HasMaxLength(300);
        b.Property(x => x.PipelineName).HasColumnName("pipeline_name").HasMaxLength(200);
        b.Property(x => x.SubPipelineName).HasColumnName("sub_pipeline_name").HasMaxLength(200);
        b.Property(x => x.ContactId).HasColumnName("contact_id").HasMaxLength(64);
        b.Property(x => x.ContactName).HasColumnName("contact_name").HasMaxLength(300);
        b.Property(x => x.Stage).HasColumnName("stage").HasMaxLength(160);
        b.Property(x => x.BiginModifiedAtUtc).HasColumnName("bigin_modified_at_utc");
        b.Property(x => x.SyncedAtUtc).HasColumnName("synced_at_utc").IsRequired();
    }
}

public sealed class ZohoBiginActivitySnapshotConfiguration : IEntityTypeConfiguration<ZohoBiginActivitySnapshot>
{
    public void Configure(EntityTypeBuilder<ZohoBiginActivitySnapshot> b)
    {
        b.ToTable("zoho_bigin_activity_snapshots", "integrations");
        b.HasKey(x => new { x.Module, x.BiginRecordId });
        b.Property(x => x.Module).HasColumnName("module").HasMaxLength(32).IsRequired();
        b.Property(x => x.BiginRecordId).HasColumnName("bigin_record_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(500).IsRequired();
        b.Property(x => x.OwnerId).HasColumnName("owner_id").HasMaxLength(64);
        b.Property(x => x.OwnerName).HasColumnName("owner_name").HasMaxLength(200);
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(120);
        b.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(64);
        b.Property(x => x.DueDate).HasColumnName("due_date");
        b.Property(x => x.ScheduledStartUtc).HasColumnName("scheduled_start_utc");
        b.Property(x => x.ScheduledEndUtc).HasColumnName("scheduled_end_utc");
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(4000);
        b.Property(x => x.ReminderSummary).HasColumnName("reminder_summary").HasMaxLength(300);
        b.Property(x => x.RepeatSummary).HasColumnName("repeat_summary").HasMaxLength(300);
        b.Property(x => x.TagsCsv).HasColumnName("tags_csv").HasMaxLength(500);
        b.Property(x => x.CallType).HasColumnName("call_type").HasMaxLength(80);
        b.Property(x => x.CallDuration).HasColumnName("call_duration").HasMaxLength(64);
        b.Property(x => x.RelatedModule).HasColumnName("related_module").HasMaxLength(64);
        b.Property(x => x.RelatedRecordId).HasColumnName("related_record_id").HasMaxLength(64);
        b.Property(x => x.RelatedName).HasColumnName("related_name").HasMaxLength(300);
        b.Property(x => x.ContactId).HasColumnName("contact_id").HasMaxLength(64);
        b.Property(x => x.ContactName).HasColumnName("contact_name").HasMaxLength(300);
        b.Property(x => x.AccountName).HasColumnName("account_name").HasMaxLength(300);
        b.Property(x => x.PipelineLabel).HasColumnName("pipeline_label").HasMaxLength(300);
        b.Property(x => x.CreatedById).HasColumnName("created_by_id").HasMaxLength(64);
        b.Property(x => x.CreatedByName).HasColumnName("created_by_name").HasMaxLength(200);
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        b.Property(x => x.ModifiedById).HasColumnName("modified_by_id").HasMaxLength(64);
        b.Property(x => x.ModifiedByName).HasColumnName("modified_by_name").HasMaxLength(200);
        b.Property(x => x.ModifiedAtUtc).HasColumnName("modified_at_utc");
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted").IsRequired();
        b.Property(x => x.DeletionType).HasColumnName("deletion_type").HasMaxLength(32);
        b.Property(x => x.DeletedByName).HasColumnName("deleted_by_name").HasMaxLength(200);
        b.Property(x => x.DeletedAtUtc).HasColumnName("deleted_at_utc");
        b.Property(x => x.LastSyncedAtUtc).HasColumnName("last_synced_at_utc").IsRequired();

        b.HasIndex(x => new { x.Module, x.IsDeleted, x.DueDate }).HasDatabaseName("ix_zoho_bigin_snapshots_mod_del_due");
        b.HasIndex(x => new { x.Module, x.ModifiedAtUtc }).HasDatabaseName("ix_zoho_bigin_snapshots_mod_modtime");
    }
}

public sealed class ZohoBiginAuditEventConfiguration : IEntityTypeConfiguration<ZohoBiginAuditEvent>
{
    public void Configure(EntityTypeBuilder<ZohoBiginAuditEvent> b)
    {
        b.ToTable("zoho_bigin_audit_events", "integrations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.DedupeKey).HasColumnName("dedupe_key").HasMaxLength(256).IsRequired();
        b.Property(x => x.BiginRecordId).HasColumnName("bigin_record_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.DoneBy).HasColumnName("done_by").HasMaxLength(200).IsRequired();
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(64).IsRequired();
        b.Property(x => x.Module).HasColumnName("module").HasMaxLength(64).IsRequired();
        b.Property(x => x.RecordName).HasColumnName("record_name").HasMaxLength(500).IsRequired();
        b.Property(x => x.RelatedModule).HasColumnName("related_module").HasMaxLength(64).IsRequired();
        b.Property(x => x.RelatedName).HasColumnName("related_name").HasMaxLength(300).IsRequired();
        b.Property(x => x.AccountName).HasColumnName("account_name").HasMaxLength(300).IsRequired();
        b.Property(x => x.AuditedAtUtc).HasColumnName("audited_at_utc").IsRequired();
        b.Property(x => x.AuditedTimeLocal).HasColumnName("audited_time_local").HasMaxLength(32).IsRequired();
        b.Property(x => x.Pipeline).HasColumnName("pipeline").HasMaxLength(300).IsRequired();
        b.Property(x => x.ResolutionSource).HasColumnName("resolution_source").HasMaxLength(48).IsRequired();
        b.Property(x => x.RecordedAtUtc).HasColumnName("recorded_at_utc").IsRequired();

        b.HasIndex(x => x.DedupeKey).IsUnique().HasDatabaseName("ux_zoho_bigin_audit_events_dedupe");
        b.HasIndex(x => x.AuditedAtUtc).HasDatabaseName("ix_zoho_bigin_audit_events_audited_utc");
    }
}
