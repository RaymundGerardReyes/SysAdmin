using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessIdSequences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "service_business_id_seq",
                schema: "access");

            migrationBuilder.CreateSequence(
                name: "subscription_business_id_seq",
                schema: "billing");

            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    max_sub bigint;
                    max_svc bigint;
                BEGIN
                    SELECT MAX(substring(subscription_business_id FROM '^SUB-([0-9]+)$')::bigint)
                    INTO max_sub
                    FROM billing.subscriptions
                    WHERE subscription_business_id ~ '^SUB-[0-9]+$';

                    IF max_sub IS NOT NULL AND max_sub > 0 THEN
                        PERFORM setval('billing.subscription_business_id_seq', max_sub, true);
                    END IF;

                    SELECT MAX(substring(service_business_id FROM '^SVC-([0-9]+)$')::bigint)
                    INTO max_svc
                    FROM access.services
                    WHERE service_business_id ~ '^SVC-[0-9]+$';

                    IF max_svc IS NOT NULL AND max_svc > 0 THEN
                        PERFORM setval('access.service_business_id_seq', max_svc, true);
                    END IF;

                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE, SELECT ON SEQUENCE billing.subscription_business_id_seq TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE access.service_business_id_seq TO eduquest_app;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "service_business_id_seq",
                schema: "access");

            migrationBuilder.DropSequence(
                name: "subscription_business_id_seq",
                schema: "billing");
        }
    }
}
