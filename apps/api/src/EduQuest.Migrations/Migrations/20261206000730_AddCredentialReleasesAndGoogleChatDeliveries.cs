using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddCredentialReleasesAndGoogleChatDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "external_message_id",
                schema: "notifications",
                table: "notification_deliveries",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "external_request_id",
                schema: "notifications",
                table: "notification_deliveries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "external_space_name",
                schema: "notifications",
                table: "notification_deliveries",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "credential_releases",
                schema: "access",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    access_assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credential_vault_ref_snapshot = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    secret_version_ref = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    issued_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    consumed_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_releases", x => x.id);
                    table.ForeignKey(
                        name: "FK_credential_releases_access_assignments_access_assignment_id",
                        column: x => x.access_assignment_id,
                        principalSchema: "access",
                        principalTable: "access_assignments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_credential_releases_service_accounts_service_account_id",
                        column: x => x.service_account_id,
                        principalSchema: "access",
                        principalTable: "service_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_chat_identities",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    google_chat_user_resource_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    direct_message_space_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    resolution_source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    verified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_chat_identities", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_notification_channel_request",
                schema: "notifications",
                table: "notification_deliveries",
                columns: new[] { "notification_id", "channel", "external_request_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credential_releases_account_pending",
                schema: "access",
                table: "credential_releases",
                column: "service_account_id",
                filter: "consumed_at_utc IS NULL AND revoked_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_credential_releases_assignment_pending",
                schema: "access",
                table: "credential_releases",
                column: "access_assignment_id",
                filter: "consumed_at_utc IS NULL AND revoked_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_credential_releases_recipient_pending",
                schema: "access",
                table: "credential_releases",
                columns: new[] { "recipient_employee_id", "expires_at_utc" },
                filter: "consumed_at_utc IS NULL AND revoked_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_employee_chat_identities_chat_user",
                schema: "notifications",
                table: "employee_chat_identities",
                column: "google_chat_user_resource_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_employee_chat_identities_employee_id",
                schema: "notifications",
                table: "employee_chat_identities",
                column: "employee_id",
                unique: true);

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON access.credential_releases TO eduquest_app;
                    REVOKE DELETE, TRUNCATE ON access.credential_releases FROM eduquest_app;
                    GRANT SELECT, INSERT, UPDATE ON notifications.employee_chat_identities TO eduquest_app;
                    REVOKE DELETE, TRUNCATE ON notifications.employee_chat_identities FROM eduquest_app;
                  END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credential_releases",
                schema: "access");

            migrationBuilder.DropTable(
                name: "employee_chat_identities",
                schema: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_notification_deliveries_notification_channel_request",
                schema: "notifications",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "external_message_id",
                schema: "notifications",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "external_request_id",
                schema: "notifications",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "external_space_name",
                schema: "notifications",
                table: "notification_deliveries");
        }
    }
}
