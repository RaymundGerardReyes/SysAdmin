using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexesAndSchemaHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_idempotency_records_key_command",
                schema: "outbox",
                table: "idempotency_records");

            migrationBuilder.AlterColumn<string>(
                name: "target_business_id",
                schema: "migration",
                table: "source_record_provenances",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AddColumn<string>(
                name: "actor_id",
                schema: "outbox",
                table: "idempotency_records",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "anonymous");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_status_verified_due",
                schema: "billing",
                table: "subscriptions",
                columns: new[] { "status", "verified_next_due_date" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_dead_letter",
                schema: "outbox",
                table: "outbox_messages",
                column: "dead_lettered_at_utc",
                filter: "dead_lettered_at_utc IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_login_registry_shadow_rows_last_observed",
                schema: "migration",
                table: "login_registry_shadow_rows",
                column: "last_observed_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ux_idempotency_records_actor_key_command",
                schema: "outbox",
                table: "idempotency_records",
                columns: new[] { "actor_id", "idempotency_key", "command_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_application_users_linked_employee_id",
                schema: "identity",
                table: "application_users",
                column: "linked_employee_id",
                filter: "linked_employee_id IS NOT NULL");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_employees_duplicate_blocking_key ON core.employees (duplicate_blocking_key);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_notifications_inbox_lower_scope ON notifications.notifications (lower(recipient_scope), is_dismissed, occurred_at_utc DESC, id DESC);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS notifications.ix_notifications_inbox_lower_scope;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS core.ix_employees_duplicate_blocking_key;");
            migrationBuilder.DropIndex(
                name: "ix_subscriptions_status_verified_due",
                schema: "billing",
                table: "subscriptions");

            migrationBuilder.DropIndex(
                name: "ix_outbox_messages_dead_letter",
                schema: "outbox",
                table: "outbox_messages");

            migrationBuilder.DropIndex(
                name: "ix_login_registry_shadow_rows_last_observed",
                schema: "migration",
                table: "login_registry_shadow_rows");

            migrationBuilder.DropIndex(
                name: "ux_idempotency_records_actor_key_command",
                schema: "outbox",
                table: "idempotency_records");

            migrationBuilder.DropIndex(
                name: "ix_application_users_linked_employee_id",
                schema: "identity",
                table: "application_users");

            migrationBuilder.DropColumn(
                name: "actor_id",
                schema: "outbox",
                table: "idempotency_records");

            migrationBuilder.AlterColumn<string>(
                name: "target_business_id",
                schema: "migration",
                table: "source_record_provenances",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.CreateIndex(
                name: "ux_idempotency_records_key_command",
                schema: "outbox",
                table: "idempotency_records",
                columns: new[] { "idempotency_key", "command_name" },
                unique: true);
        }
    }
}
