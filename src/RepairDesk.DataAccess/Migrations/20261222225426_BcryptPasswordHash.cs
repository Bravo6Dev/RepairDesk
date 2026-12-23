using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    public partial class BcryptPasswordHash : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
