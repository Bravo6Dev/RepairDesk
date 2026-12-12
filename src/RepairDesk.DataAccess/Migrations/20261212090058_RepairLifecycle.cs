using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RepairLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_repair_orders_device_id",
                table: "repair_orders");

            migrationBuilder.AddColumn<string>(
                name: "cancellation_reason",
                table: "repair_orders",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "cancelled_at",
                table: "repair_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "diagnosis",
                table: "repair_orders",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "estimated_cost",
                table: "repair_orders",
                type: "numeric(12,3)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "repair_approvals",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    repair_order_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    approved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    staff_account_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repair_approvals", x => x.id);
                    table.CheckConstraint("ck_repair_approvals_amount_non_negative", "amount >= 0");
                    table.ForeignKey(
                        name: "FK_repair_approvals_repair_orders_repair_order_id",
                        column: x => x.repair_order_id,
                        principalTable: "repair_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_repair_approvals_staff_accounts_staff_account_id",
                        column: x => x.staff_account_id,
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "repair_status_history",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    repair_order_id = table.Column<int>(type: "integer", nullable: false),
                    from_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    to_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    staff_account_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repair_status_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_repair_status_history_repair_orders_repair_order_id",
                        column: x => x.repair_order_id,
                        principalTable: "repair_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_repair_status_history_staff_accounts_staff_account_id",
                        column: x => x.staff_account_id,
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_repair_orders_active_device",
                table: "repair_orders",
                column: "device_id",
                unique: true,
                filter: "status NOT IN ('Delivered', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_repair_orders_cancelled_has_reason",
                table: "repair_orders",
                sql: "status <> 'Cancelled' OR (cancellation_reason IS NOT NULL AND cancelled_at IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_repair_orders_costs_non_negative",
                table: "repair_orders",
                sql: "estimated_cost IS NULL OR estimated_cost >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_repair_approvals_repair_approved_at",
                table: "repair_approvals",
                columns: new[] { "repair_order_id", "approved_at" });

            migrationBuilder.CreateIndex(
                name: "ix_repair_approvals_staff_account_id",
                table: "repair_approvals",
                column: "staff_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_repair_status_history_repair_changed_at",
                table: "repair_status_history",
                columns: new[] { "repair_order_id", "changed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_repair_status_history_staff_account_id",
                table: "repair_status_history",
                column: "staff_account_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "repair_approvals");

            migrationBuilder.DropTable(
                name: "repair_status_history");

            migrationBuilder.DropIndex(
                name: "ux_repair_orders_active_device",
                table: "repair_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_repair_orders_cancelled_has_reason",
                table: "repair_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_repair_orders_costs_non_negative",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "cancellation_reason",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "diagnosis",
                table: "repair_orders");

            migrationBuilder.DropColumn(
                name: "estimated_cost",
                table: "repair_orders");

            migrationBuilder.CreateIndex(
                name: "ix_repair_orders_device_id",
                table: "repair_orders",
                column: "device_id");
        }
    }
}
