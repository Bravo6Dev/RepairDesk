using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RepairPartsLaborCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "repair_order_id",
                table: "stock_movements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "repair_part_id",
                table: "stock_movements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "completed_at",
                table: "repair_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "invoiced_at",
                table: "repair_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "labor_cost",
                table: "repair_orders",
                type: "numeric(12,3)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "repair_parts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    repair_order_id = table.Column<int>(type: "integer", nullable: false),
                    spare_part_id = table.Column<int>(type: "integer", nullable: false),
                    quantity_consumed = table.Column<int>(type: "integer", nullable: false),
                    quantity_returned = table.Column<int>(type: "integer", nullable: false),
                    unit_selling_price = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    unit_purchase_price = table.Column<decimal>(type: "numeric(12,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repair_parts", x => x.id);
                    table.CheckConstraint("ck_repair_parts_prices_non_negative", "unit_selling_price >= 0 AND unit_purchase_price >= 0");
                    table.CheckConstraint("ck_repair_parts_quantities", "quantity_consumed > 0 AND quantity_returned >= 0 AND quantity_returned <= quantity_consumed");
                    table.ForeignKey(
                        name: "FK_repair_parts_repair_orders_repair_order_id",
                        column: x => x.repair_order_id,
                        principalTable: "repair_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_repair_parts_spare_parts_spare_part_id",
                        column: x => x.spare_part_id,
                        principalTable: "spare_parts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_repair_order_id",
                table: "stock_movements",
                column: "repair_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_repair_part_id",
                table: "stock_movements",
                column: "repair_part_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_repair_orders_completed_has_date",
                table: "repair_orders",
                sql: "status <> 'Completed' OR completed_at IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_repair_orders_invoiced_state",
                table: "repair_orders",
                sql: "invoiced_at IS NULL OR status IN ('Completed', 'Delivered')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_repair_orders_labor_non_negative",
                table: "repair_orders",
                sql: "labor_cost >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_repair_parts_spare_part_id",
                table: "repair_parts",
                column: "spare_part_id");

            migrationBuilder.CreateIndex(
                name: "ux_repair_parts_repair_part",
                table: "repair_parts",
                columns: new[] { "repair_order_id", "spare_part_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_movements_repair_orders_repair_order_id",
                table: "stock_movements",
                column: "repair_order_id",
                principalTable: "repair_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_movements_repair_parts_repair_part_id",
                table: "stock_movements",
                column: "repair_part_id",
                principalTable: "repair_parts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_stock_movements_repair_orders_repair_order_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_movements_repair_parts_repair_part_id",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "repair_parts");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_repair_order_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_repair_part_id",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_repair_orders_completed_has_date",
                table: "repair_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_repair_orders_invoiced_state",
                table: "repair_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_repair_orders_labor_non_negative",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "repair_order_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "repair_part_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "invoiced_at",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "labor_cost",
                table: "repair_orders");
        }
    }
}
