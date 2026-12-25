using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmDistributionSchedulesAndDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reporting");

            migrationBuilder.CreateSequence(
                name: "crm_delivery_business_id_seq",
                schema: "reporting");

            migrationBuilder.CreateSequence(
                name: "crm_schedule_business_id_seq",
                schema: "reporting");

            migrationBuilder.CreateTable(
                name: "crm_autosend_schedules",
                schema: "reporting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    schedule_business_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    owner_application_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    purpose_summary = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    report_kind = table.Column<int>(type: "integer", nullable: false),
                    source_kind = table.Column<int>(type: "integer", nullable: false),
                    staged_file_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    staged_file_bytes = table.Column<byte[]>(type: "bytea", nullable: true),
                    staged_schedule_file_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    staged_schedule_file_bytes = table.Column<byte[]>(type: "bytea", nullable: true),
                    google_sheet_id = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    google_sheet_tab_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    filter_snapshot_json = table.Column<string>(type: "jsonb", nullable: false),
                    format_list_csv = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    visibility_mode = table.Column<int>(type: "integer", nullable: false),
                    target_space_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    authorized_viewer_emails_json = table.Column<string>(type: "jsonb", nullable: false),
                    self_scope_per_recipient_dm = table.Column<bool>(type: "boolean", nullable: false),
                    cover_message_template = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    cadence = table.Column<int>(type: "integer", nullable: false),
                    days_of_week_mask = table.Column<int>(type: "integer", nullable: false),
                    local_send_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    iana_time_zone = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    effective_from_date = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_until_date = table.Column<DateOnly>(type: "date", nullable: true),
                    rolling_window_days = table.Column<int>(type: "integer", nullable: false),
                    retention_days = table.Column<int>(type: "integer", nullable: false),
                    next_run_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_run_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_run_status = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_actor_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_autosend_schedules", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_report_deliveries",
                schema: "reporting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    delivery_business_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: true),
                    owner_application_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sender_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    report_kind = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: false),
                    purpose_summary = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    window_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    included_actors_json = table.Column<string>(type: "jsonb", nullable: false),
                    visibility_mode = table.Column<int>(type: "integer", nullable: false),
                    target_space_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    cover_message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    self_scope_per_recipient_dm = table.Column<bool>(type: "boolean", nullable: false),
                    google_chat_message_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    delivery_status = table.Column<int>(type: "integer", nullable: false),
                    failure_detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    report_summary_json = table.Column<string>(type: "jsonb", nullable: false),
                    primary_file_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    primary_content_type = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    primary_file_bytes = table.Column<byte[]>(type: "bytea", nullable: true),
                    primary_file_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    additional_artifacts_json = table.Column<string>(type: "jsonb", nullable: true),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payload_pruned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_actor_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_report_deliveries", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_report_viewer_grants",
                schema: "reporting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    delivery_id = table.Column<Guid>(type: "uuid", nullable: false),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    dm_space_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    dm_message_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    delivery_status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    first_viewed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_downloaded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    download_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_report_viewer_grants", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_report_viewer_grants_crm_report_deliveries_delivery_id",
                        column: x => x.delivery_id,
                        principalSchema: "reporting",
                        principalTable: "crm_report_deliveries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_autosend_schedules_schedule_business_id",
                schema: "reporting",
                table: "crm_autosend_schedules",
                column: "schedule_business_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_autosend_schedules_status_next_run_at_utc",
                schema: "reporting",
                table: "crm_autosend_schedules",
                columns: new[] { "status", "next_run_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_report_deliveries_delivery_business_id",
                schema: "reporting",
                table: "crm_report_deliveries",
                column: "delivery_business_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_report_deliveries_expires_at_utc",
                schema: "reporting",
                table: "crm_report_deliveries",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_crm_report_deliveries_schedule_id",
                schema: "reporting",
                table: "crm_report_deliveries",
                column: "schedule_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_report_viewer_grants_delivery_id_normalized_email",
                schema: "reporting",
                table: "crm_report_viewer_grants",
                columns: new[] { "delivery_id", "normalized_email" },
                unique: true);

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE ON SCHEMA reporting TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON reporting.crm_autosend_schedules TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE ON reporting.crm_report_deliveries TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE ON reporting.crm_report_viewer_grants TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE reporting.crm_schedule_business_id_seq TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE reporting.crm_delivery_business_id_seq TO eduquest_app;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_autosend_schedules",
                schema: "reporting");

            migrationBuilder.DropTable(
                name: "crm_report_viewer_grants",
                schema: "reporting");

            migrationBuilder.DropTable(
                name: "crm_report_deliveries",
                schema: "reporting");

            migrationBuilder.DropSequence(
                name: "crm_delivery_business_id_seq",
                schema: "reporting");

            migrationBuilder.DropSequence(
                name: "crm_schedule_business_id_seq",
                schema: "reporting");
        }
    }
}
