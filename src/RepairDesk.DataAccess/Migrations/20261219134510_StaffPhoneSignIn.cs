using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class StaffPhoneSignIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Restrictive foreign keys abort this reset if staff are referenced by business history.
            migrationBuilder.Sql("DELETE FROM staff_accounts");

            migrationBuilder.DropIndex(
                name: "ux_staff_accounts_username",
                table: "staff_accounts");

            migrationBuilder.RenameColumn(
                name: "username",
                table: "staff_accounts",
                newName: "display_name");

            migrationBuilder.AddColumn<string>(
                name: "phone_number",
                table: "staff_accounts",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "ux_staff_accounts_phone_number",
                table: "staff_accounts",
                column: "phone_number",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_accounts_phone_number",
                table: "staff_accounts",
                sql: "phone_number ~ '^09[1-4][0-9]{7}$'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_staff_accounts_phone_number",
                table: "staff_accounts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_accounts_phone_number",
                table: "staff_accounts");

            migrationBuilder.DropColumn(
                name: "phone_number",
                table: "staff_accounts");

            migrationBuilder.RenameColumn(
                name: "display_name",
                table: "staff_accounts",
                newName: "username");

            migrationBuilder.CreateIndex(
                name: "ux_staff_accounts_username",
                table: "staff_accounts",
                column: "username",
                unique: true);
        }
    }
}
