using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class BcryptPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PBKDF2 hashes cannot be converted to BCrypt, so accounts are recreated at first-run setup.
            // Restrictive foreign keys abort this reset if staff are referenced by business history.
            migrationBuilder.Sql("DELETE FROM staff_accounts");

            migrationBuilder.DropColumn(
                name: "iterations",
                table: "staff_accounts");

            migrationBuilder.DropColumn(
                name: "password_salt",
                table: "staff_accounts");

            migrationBuilder.DropColumn(
                name: "password_hash",
                table: "staff_accounts");

            migrationBuilder.AddColumn<string>(
                name: "password_hash",
                table: "staff_accounts",
                type: "text",
                nullable: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM staff_accounts");

            migrationBuilder.DropColumn(
                name: "password_hash",
                table: "staff_accounts");

            migrationBuilder.AddColumn<byte[]>(
                name: "password_hash",
                table: "staff_accounts",
                type: "bytea",
                nullable: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "password_salt",
                table: "staff_accounts",
                type: "bytea",
                nullable: false);

            migrationBuilder.AddColumn<int>(
                name: "iterations",
                table: "staff_accounts",
                type: "integer",
                nullable: false);
        }
    }
}
