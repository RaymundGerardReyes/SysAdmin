using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduQuest.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddRemainingBusinessIdSequences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE SEQUENCE IF NOT EXISTS core.department_business_id_seq START WITH 1 INCREMENT BY 1 NO CYCLE;
                CREATE SEQUENCE IF NOT EXISTS core.employee_business_id_seq START WITH 1 INCREMENT BY 1 NO CYCLE;
                CREATE SEQUENCE IF NOT EXISTS billing.payment_business_id_seq START WITH 1 INCREMENT BY 1 NO CYCLE;
                CREATE SEQUENCE IF NOT EXISTS identity.user_business_id_seq START WITH 1 INCREMENT BY 1 NO CYCLE;

                DO $$
                DECLARE
                    max_dept bigint;
                    max_emp bigint;
                    max_usr bigint;
                    max_pay bigint;
                BEGIN
                    SELECT MAX(substring(department_business_id FROM '^DEPT-([0-9]+)$')::bigint)
                    INTO max_dept
                    FROM core.departments
                    WHERE department_business_id ~ '^DEPT-[0-9]+$';

                    IF max_dept IS NOT NULL AND max_dept > 0 THEN
                        PERFORM setval('core.department_business_id_seq', max_dept, true);
                    END IF;

                    SELECT MAX(substring(employee_business_id FROM '^EMP-([0-9]+)$')::bigint)
                    INTO max_emp
                    FROM core.employees
                    WHERE employee_business_id ~ '^EMP-[0-9]+$';

                    IF max_emp IS NOT NULL AND max_emp > 0 THEN
                        PERFORM setval('core.employee_business_id_seq', max_emp, true);
                    END IF;

                    SELECT MAX(substring(user_business_id FROM '^USR-([0-9]+)$')::bigint)
                    INTO max_usr
                    FROM identity.application_users
                    WHERE user_business_id ~ '^USR-[0-9]+$';

                    IF max_usr IS NOT NULL AND max_usr > 0 THEN
                        PERFORM setval('identity.user_business_id_seq', max_usr, true);
                    END IF;

                    SELECT MAX(substring(payment_business_id FROM '^PAY-([0-9]+)$')::bigint)
                    INTO max_pay
                    FROM billing.payments
                    WHERE payment_business_id ~ '^PAY-[0-9]+$';

                    IF max_pay IS NOT NULL AND max_pay > 0 THEN
                        PERFORM setval('billing.payment_business_id_seq', max_pay, true);
                    END IF;

                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                        GRANT USAGE, SELECT ON SEQUENCE core.department_business_id_seq TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE core.employee_business_id_seq TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE identity.user_business_id_seq TO eduquest_app;
                        GRANT USAGE, SELECT ON SEQUENCE billing.payment_business_id_seq TO eduquest_app;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP SEQUENCE IF EXISTS core.department_business_id_seq;
                DROP SEQUENCE IF EXISTS core.employee_business_id_seq;
                DROP SEQUENCE IF EXISTS billing.payment_business_id_seq;
                DROP SEQUENCE IF EXISTS identity.user_business_id_seq;
                """);
        }
    }
}
