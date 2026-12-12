using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SpareParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "spare_parts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    category = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    purchase_price = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    selling_price = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    min_stock = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_spare_parts", x => x.id);
                    table.CheckConstraint("ck_spare_parts_min_stock_non_negative", "min_stock >= 0");
                    table.CheckConstraint("ck_spare_parts_prices_non_negative", "purchase_price >= 0 AND selling_price >= 0");
                    table.CheckConstraint("ck_spare_parts_quantity_non_negative", "quantity >= 0");
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    spare_part_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantity_delta = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    staff_account_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_movements", x => x.id);
                    table.CheckConstraint("ck_stock_movements_delta_non_zero", "quantity_delta <> 0");
                    table.ForeignKey(
                        name: "FK_stock_movements_spare_parts_spare_part_id",
                        column: x => x.spare_part_id,
                        principalTable: "spare_parts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_movements_staff_accounts_staff_account_id",
                        column: x => x.staff_account_id,
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_spare_parts_category",
                table: "spare_parts",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "ux_spare_parts_sku",
                table: "spare_parts",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_spare_part_created_at",
                table: "stock_movements",
                columns: new[] { "spare_part_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_staff_account_id",
                table: "stock_movements",
                column: "staff_account_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "spare_parts");
        }
    }
}
