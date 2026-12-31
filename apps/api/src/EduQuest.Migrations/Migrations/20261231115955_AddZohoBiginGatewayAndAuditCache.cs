using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddZohoBiginGatewayAndAuditCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "zoho_bigin_activity_snapshots",
                schema: "integrations",
                columns: table => new
                {
                    module = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    bigin_record_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    subject = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    owner_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    owner_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    status = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    priority = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    scheduled_start_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    scheduled_end_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    reminder_summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    repeat_summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tags_csv = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    call_type = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    call_duration = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    related_module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    related_record_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    related_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    contact_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    contact_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    account_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    pipeline_label = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    modified_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deletion_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    deleted_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    deleted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_synced_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zoho_bigin_activity_snapshots", x => new { x.module, x.bigin_record_id });
                });

            migrationBuilder.CreateTable(
                name: "zoho_bigin_audit_events",
                schema: "integrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dedupe_key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    bigin_record_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    done_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    record_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    related_module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    related_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    account_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    audited_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    audited_time_local = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    pipeline = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    resolution_source = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    recorded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zoho_bigin_audit_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "zoho_bigin_connections",
                schema: "integrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    connection_key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    data_center = table.Column<int>(type: "integer", nullable: false),
                    org_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    org_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    org_time_zone = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    license_edition = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    connected_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    connected_zoho_user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    connected_zoho_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    connected_profile_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    is_admin_profile = table.Column<bool>(type: "boolean", nullable: false),
                    granted_scopes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    encrypted_access_token = table.Column<byte[]>(type: "bytea", nullable: true),
                    access_token_nonce = table.Column<byte[]>(type: "bytea", maxLength: 12, nullable: true),
                    access_token_tag = table.Column<byte[]>(type: "bytea", maxLength: 16, nullable: true),
                    access_token_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    encrypted_refresh_token = table.Column<byte[]>(type: "bytea", nullable: true),
                    refresh_token_nonce = table.Column<byte[]>(type: "bytea", maxLength: 12, nullable: true),
                    refresh_token_tag = table.Column<byte[]>(type: "bytea", maxLength: 16, nullable: true),
                    key_version = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    supports_if_modified_since = table.Column<bool>(type: "boolean", nullable: false),
                    discovered_schema_json = table.Column<string>(type: "jsonb", nullable: true),
                    last_preflight_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_preflight_summary_json = table.Column<string>(type: "jsonb", nullable: true),
                    last_metadata_sync_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_activity_sync_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_deleted_sync_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_count_reconcile_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_sync_summary_json = table.Column<string>(type: "jsonb", nullable: true),
                    last_error_code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    last_error_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    connected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_refreshed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    disconnected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zoho_bigin_connections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "zoho_bigin_parent_cache",
                schema: "integrations",
                columns: table => new
                {
                    entity_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    bigin_record_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    display_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    account_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    account_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    pipeline_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sub_pipeline_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    contact_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    contact_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    stage = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    bigin_modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    synced_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zoho_bigin_parent_cache", x => new { x.entity_kind, x.bigin_record_id });
                });

            migrationBuilder.CreateIndex(
                name: "ix_zoho_bigin_snapshots_mod_del_due",
                schema: "integrations",
                table: "zoho_bigin_activity_snapshots",
                columns: new[] { "module", "is_deleted", "due_date" });

            migrationBuilder.CreateIndex(
                name: "ix_zoho_bigin_snapshots_mod_modtime",
                schema: "integrations",
                table: "zoho_bigin_activity_snapshots",
                columns: new[] { "module", "modified_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_zoho_bigin_audit_events_audited_utc",
                schema: "integrations",
                table: "zoho_bigin_audit_events",
                column: "audited_at_utc");

            migrationBuilder.CreateIndex(
                name: "ux_zoho_bigin_audit_events_dedupe",
                schema: "integrations",
                table: "zoho_bigin_audit_events",
                column: "dedupe_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_zoho_bigin_connections_key",
                schema: "integrations",
                table: "zoho_bigin_connections",
                column: "connection_key",
                unique: true);

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE ON SCHEMA integrations TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE integrations.zoho_bigin_connections TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE integrations.zoho_bigin_parent_cache TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE integrations.zoho_bigin_activity_snapshots TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE integrations.zoho_bigin_audit_events TO eduquest_app;
                    END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "zoho_bigin_activity_snapshots",
                schema: "integrations");

            migrationBuilder.DropTable(
                name: "zoho_bigin_audit_events",
                schema: "integrations");

            migrationBuilder.DropTable(
                name: "zoho_bigin_connections",
                schema: "integrations");

            migrationBuilder.DropTable(
                name: "zoho_bigin_parent_cache",
                schema: "integrations");
        }
    }
}
