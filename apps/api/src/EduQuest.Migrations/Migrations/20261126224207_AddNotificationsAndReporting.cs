using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationsAndReporting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "notifications");

            migrationBuilder.CreateTable(
                name: "notification_rules",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    trigger_type = table.Column<int>(type: "integer", nullable: false),
                    lead_days = table.Column<int>(type: "integer", nullable: true),
                    severity = table.Column<int>(type: "integer", nullable: false),
                    target_role_or_scope = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_rules", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    deduplication_key = table.Column<string>(type: "character varying(192)", maxLength: 192, nullable: false),
                    rule_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    trigger_type = table.Column<int>(type: "integer", nullable: false),
                    severity = table.Column<int>(type: "integer", nullable: false),
                    recipient_scope = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    subject_entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subject_entity_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    action_route = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    read_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    read_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    is_dismissed = table.Column<bool>(type: "boolean", nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notification_deliveries",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    notification_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    attempt_number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    error_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    error_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attempted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_deliveries", x => x.id);
                    table.ForeignKey(
                        name: "FK_notification_deliveries_notifications_notification_id",
                        column: x => x.notification_id,
                        principalSchema: "notifications",
                        principalTable: "notifications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_notification_attempt",
                schema: "notifications",
                table: "notification_deliveries",
                columns: new[] { "notification_id", "attempt_number" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_rules_trigger_enabled",
                schema: "notifications",
                table: "notification_rules",
                columns: new[] { "trigger_type", "is_enabled" });

            migrationBuilder.CreateIndex(
                name: "ux_notification_rules_code",
                schema: "notifications",
                table: "notification_rules",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notifications_inbox_cursor",
                schema: "notifications",
                table: "notifications",
                columns: new[] { "recipient_scope", "is_dismissed", "occurred_at_utc", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_notifications_dedup_key",
                schema: "notifications",
                table: "notifications",
                column: "deduplication_key",
                unique: true);

            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS pg_trgm;

                CREATE INDEX IF NOT EXISTS ix_employees_ranked_search_fts
                    ON core.employees
                    USING gin (to_tsvector('simple', coalesce(derived_full_name, '') || ' ' || coalesce(job_title, '') || ' ' || coalesce(work_email, '')));
                CREATE INDEX IF NOT EXISTS ix_employees_ranked_search_trgm
                    ON core.employees
                    USING gin (derived_full_name gin_trgm_ops);

                CREATE INDEX IF NOT EXISTS ix_departments_ranked_search_fts
                    ON core.departments
                    USING gin (to_tsvector('simple', coalesce(name, '') || ' ' || coalesce(description, '')));

                CREATE INDEX IF NOT EXISTS ix_services_ranked_search_fts
                    ON access.services
                    USING gin (to_tsvector('simple', coalesce(name, '') || ' ' || coalesce(category, '') || ' ' || coalesce(provider_vendor, '')));

                CREATE INDEX IF NOT EXISTS ix_subscriptions_ranked_search_fts
                    ON billing.subscriptions
                    USING gin (to_tsvector('simple', coalesce(plan_name, '')));

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                    REVOKE UPDATE, DELETE, TRUNCATE ON notifications.notification_deliveries FROM eduquest_app;
                  END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notification_deliveries",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "notification_rules",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "notifications",
                schema: "notifications");
        }
    }
}
