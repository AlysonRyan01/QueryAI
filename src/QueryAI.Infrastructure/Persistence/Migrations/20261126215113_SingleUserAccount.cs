using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QueryAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SingleUserAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_security_audit_events_users_actor_user_id",
                table: "security_audit_events");

            migrationBuilder.DropForeignKey(
                name: "fk_security_audit_events_users_target_user_id",
                table: "security_audit_events");

            migrationBuilder.Sql(
                """
                CREATE TEMP TABLE single_account_keeper ON COMMIT DROP AS
                SELECT id FROM users
                ORDER BY (role = 'Admin' AND is_active) DESC, created_at_utc, id
                LIMIT 1;

                UPDATE security_audit_events SET actor_user_id = NULL
                WHERE actor_user_id IS NOT NULL AND actor_user_id NOT IN (SELECT id FROM single_account_keeper);

                UPDATE security_audit_events SET target_user_id = NULL
                WHERE target_user_id IS NOT NULL AND target_user_id NOT IN (SELECT id FROM single_account_keeper);

                DELETE FROM users WHERE id NOT IN (SELECT id FROM single_account_keeper);

                UPDATE security_audit_events SET event_type = 'AccountCreated'
                WHERE event_type IN ('InitialAdminCreated', 'UserCreated');
                """);

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "users");

            migrationBuilder.DropColumn(
                name: "must_change_password",
                table: "users");

            migrationBuilder.DropColumn(
                name: "role",
                table: "users");

            migrationBuilder.AddForeignKey(
                name: "fk_security_audit_events_users_actor_user_id",
                table: "security_audit_events",
                column: "actor_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_security_audit_events_users_target_user_id",
                table: "security_audit_events",
                column: "target_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_users_single_account ON users ((true));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_users_single_account;");

            migrationBuilder.DropForeignKey(
                name: "fk_security_audit_events_users_actor_user_id",
                table: "security_audit_events");

            migrationBuilder.DropForeignKey(
                name: "fk_security_audit_events_users_target_user_id",
                table: "security_audit_events");

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "must_change_password",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Admin");

            migrationBuilder.AddForeignKey(
                name: "fk_security_audit_events_users_actor_user_id",
                table: "security_audit_events",
                column: "actor_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_security_audit_events_users_target_user_id",
                table: "security_audit_events",
                column: "target_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
