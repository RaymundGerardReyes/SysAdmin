using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddGoogleChatInboxConnections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "integrations");

            migrationBuilder.CreateTable(
                name: "google_chat_connections",
                schema: "integrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    google_subject = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    google_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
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
                    table.PrimaryKey("PK_google_chat_connections", x => x.id);
                    table.ForeignKey(
                        name: "FK_google_chat_connections_application_users_application_user_~",
                        column: x => x.application_user_id,
                        principalSchema: "identity",
                        principalTable: "application_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_google_chat_connections_user_id",
                schema: "integrations",
                table: "google_chat_connections",
                column: "application_user_id",
                unique: true);

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE ON SCHEMA integrations TO eduquest_app;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE integrations.google_chat_connections TO eduquest_app;
                    END IF;
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "google_chat_connections",
                schema: "integrations");
        }
    }
}
