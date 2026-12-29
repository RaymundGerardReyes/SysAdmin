using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceAccountPasswords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_account_passwords",
                schema: "access",
                columns: table => new
                {
                    service_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    password_version = table.Column<Guid>(type: "uuid", nullable: false),
                    ciphertext = table.Column<byte[]>(type: "bytea", nullable: false),
                    nonce = table.Column<byte[]>(type: "bytea", maxLength: 12, nullable: false),
                    tag = table.Column<byte[]>(type: "bytea", maxLength: 16, nullable: false),
                    key_version = table.Column<int>(type: "integer", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_account_passwords", x => x.service_account_id);
                    table.ForeignKey(
                        name: "FK_service_account_passwords_service_accounts_service_account_~",
                        column: x => x.service_account_id,
                        principalSchema: "access",
                        principalTable: "service_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE access.service_account_passwords TO eduquest_app;
                    END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_account_passwords",
                schema: "access");
        }
    }
}
