using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    public partial class StaffProfilePhoto : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "profile_photo",
                table: "staff_accounts",
                type: "bytea",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "profile_photo",
                table: "staff_accounts");
        }
    }
}
