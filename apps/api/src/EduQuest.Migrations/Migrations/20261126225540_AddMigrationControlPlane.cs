using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddMigrationControlPlane : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "migration");

            migrationBuilder.CreateTable(
                name: "contract_registry_snapshots",
                schema: "migration",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    sheet_tab_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    contract_version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    expected_fingerprint = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    observed_fingerprint = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    evaluated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract_registry_snapshots", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "data_quality_exceptions",
                schema: "migration",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_run_id = table.Column<Guid>(type: "uuid", nullable: true),
                    rule_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    severity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    source_sheet_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    source_row_number = table.Column<int>(type: "integer", nullable: false),
                    source_business_key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    field_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    is_blocking = table.Column<bool>(type: "boolean", nullable: false),
                    disposition = table.Column<int>(type: "integer", nullable: false),
                    resolution_notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    resolved_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    resolved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_data_quality_exceptions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "login_registry_shadow_rows",
                schema: "migration",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    normalized_email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    user_business_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    sheet_desired_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    row_content_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    last_observed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_login_registry_shadow_rows", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "migration_runs",
                schema: "migration",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workbook_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    manifest_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    is_dry_run = table.Column<bool>(type: "boolean", nullable: false),
                    source_row_count = table.Column<int>(type: "integer", nullable: false),
                    staged_valid_count = table.Column<int>(type: "integer", nullable: false),
                    quarantined_exception_count = table.Column<int>(type: "integer", nullable: false),
                    skipped_empty_count = table.Column<int>(type: "integer", nullable: false),
                    unresolved_blocking_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    summary_notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "source_record_provenances",
                schema: "migration",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_sheet_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    source_row_number = table.Column<int>(type: "integer", nullable: false),
                    source_row_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    target_entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    target_business_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    captured_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_source_record_provenances", x => x.id);
                    table.ForeignKey(
                        name: "FK_source_record_provenances_migration_runs_migration_run_id",
                        column: x => x.migration_run_id,
                        principalSchema: "migration",
                        principalTable: "migration_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_contract_registry_snapshots_key",
                schema: "migration",
                table: "contract_registry_snapshots",
                column: "contract_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_data_quality_exceptions_blocking",
                schema: "migration",
                table: "data_quality_exceptions",
                columns: new[] { "is_blocking", "disposition" });

            migrationBuilder.CreateIndex(
                name: "ix_data_quality_exceptions_run_cursor",
                schema: "migration",
                table: "data_quality_exceptions",
                columns: new[] { "migration_run_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_login_registry_shadow_rows_email",
                schema: "migration",
                table: "login_registry_shadow_rows",
                column: "normalized_email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_migration_runs_completed",
                schema: "migration",
                table: "migration_runs",
                columns: new[] { "completed_at_utc", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_source_record_provenances_run_sheet_row",
                schema: "migration",
                table: "source_record_provenances",
                columns: new[] { "migration_run_id", "source_sheet_name", "source_row_number" });

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                    REVOKE UPDATE, DELETE, TRUNCATE ON migration.source_record_provenances FROM eduquest_app;
                  END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contract_registry_snapshots",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "data_quality_exceptions",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "login_registry_shadow_rows",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "source_record_provenances",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "migration_runs",
                schema: "migration");
        }
    }
}
