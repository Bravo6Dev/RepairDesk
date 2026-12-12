using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class Technicians : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "technician_id",
                table: "repair_orders",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "technicians",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    specialization = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technicians", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_repair_orders_technician_id",
                table: "repair_orders",
                column: "technician_id");

            migrationBuilder.CreateIndex(
                name: "ix_technicians_full_name",
                table: "technicians",
                column: "full_name");

            migrationBuilder.AddForeignKey(
                name: "FK_repair_orders_technicians_technician_id",
                table: "repair_orders",
                column: "technician_id",
                principalTable: "technicians",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_repair_orders_technicians_technician_id",
                table: "repair_orders");

            migrationBuilder.DropTable(
                name: "technicians");

            migrationBuilder.DropIndex(
                name: "ix_repair_orders_technician_id",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "technician_id",
                table: "repair_orders");
        }
    }
}
