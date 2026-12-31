using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseRequestsAndPaymentTiming : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "purchase_request_business_id_seq",
                schema: "billing");

            migrationBuilder.AddColumn<bool>(
                name: "create_automatically",
                schema: "billing",
                table: "purchase_request_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "reminder_days",
                schema: "billing",
                table: "purchase_request_profiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "request_days",
                schema: "billing",
                table: "purchase_request_profiles",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "purchase_requests",
                schema: "billing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_request_business_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    period_key = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    service_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    plan_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cycle = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency_code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    category_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    supplier_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    supplier_address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    vat_status = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    zoho_request_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    zoho_request_number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    status_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lease_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_actor_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_requests_subscriptions_subscription_id",
                        column: x => x.subscription_id,
                        principalSchema: "billing",
                        principalTable: "subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_status_next",
                schema: "billing",
                table: "purchase_requests",
                columns: new[] { "status", "next_attempt_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_purchase_requests_business_id",
                schema: "billing",
                table: "purchase_requests",
                column: "purchase_request_business_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_purchase_requests_subscription_period",
                schema: "billing",
                table: "purchase_requests",
                columns: new[] { "subscription_id", "period_key" },
                unique: true,
                filter: "status <> 8");

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE ON SCHEMA billing TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE ON billing.purchase_requests TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE billing.purchase_request_business_id_seq TO eduquest_app;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "purchase_requests",
                schema: "billing");

            migrationBuilder.DropColumn(
                name: "create_automatically",
                schema: "billing",
                table: "purchase_request_profiles");

            migrationBuilder.DropColumn(
                name: "reminder_days",
                schema: "billing",
                table: "purchase_request_profiles");

            migrationBuilder.DropColumn(
                name: "request_days",
                schema: "billing",
                table: "purchase_request_profiles");

            migrationBuilder.DropSequence(
                name: "purchase_request_business_id_seq",
                schema: "billing");
        }
    }
}
