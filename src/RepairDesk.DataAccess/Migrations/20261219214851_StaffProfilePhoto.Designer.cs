using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using RepairDesk.DataAccess;

#nullable disable

namespace RepairDesk.DataAccess.Migrations
{
    [DbContext(typeof(RepairDbContext))]
    [Migration("20261219214851_StaffProfilePhoto")]
    partial class StaffProfilePhoto
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.16")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.HasSequence<int>("invoice_number_seq");

            modelBuilder.HasSequence<int>("repair_number_seq");

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Customer", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<string>("Address")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("address");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<string>("Email")
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("email");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("full_name");

                    b.Property<string>("Notes")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)")
                        .HasColumnName("notes");

                    b.Property<string>("Phone")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("phone");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("FullName")
                        .HasDatabaseName("ix_customers_full_name");

                    b.HasIndex("Phone")
                        .HasDatabaseName("ix_customers_phone");

                    b.ToTable("customers", (string)null);
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Device", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<string>("Brand")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)")
                        .HasColumnName("brand");

                    b.Property<int>("CustomerId")
                        .HasColumnType("integer")
                        .HasColumnName("customer_id");

                    b.Property<string>("Model")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("character varying(120)")
                        .HasColumnName("model");

                    b.Property<string>("Notes")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)")
                        .HasColumnName("notes");

                    b.Property<string>("SerialNumber")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("serial_number");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("type");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("CustomerId")
                        .HasDatabaseName("ix_devices_customer_id");

                    b.HasIndex("SerialNumber")
                        .HasDatabaseName("ix_devices_serial_number");

                    b.ToTable("devices", (string)null);
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Invoice", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<decimal>("Discount")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("discount");

                    b.Property<string>("InvoiceNumber")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("invoice_number")
                        .HasDefaultValueSql("'INV-' || lpad(nextval('invoice_number_seq')::text, 6, '0')");

                    b.Property<DateTime>("IssuedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("issued_at");

                    b.Property<decimal>("LaborAmount")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("labor_amount");

                    b.Property<decimal>("PaidAmount")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("numeric(12,3)")
                        .HasDefaultValue(0m)
                        .HasColumnName("paid_amount");

                    b.Property<int>("RepairOrderId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_order_id");

                    b.Property<decimal>("Subtotal")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("subtotal");

                    b.Property<decimal>("Total")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("total");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("updated_at");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("InvoiceNumber")
                        .IsUnique()
                        .HasDatabaseName("ux_invoices_invoice_number");

                    b.HasIndex("RepairOrderId")
                        .IsUnique()
                        .HasDatabaseName("ux_invoices_repair_order_id");

                    b.ToTable("invoices", null, t =>
                        {
                            t.HasCheckConstraint("ck_invoices_amounts_non_negative", "labor_amount >= 0 AND subtotal >= 0 AND discount >= 0");

                            t.HasCheckConstraint("ck_invoices_discount_within_subtotal", "discount <= subtotal");

                            t.HasCheckConstraint("ck_invoices_paid_within_total", "paid_amount >= 0 AND paid_amount <= total");

                            t.HasCheckConstraint("ck_invoices_total_consistent", "total = subtotal - discount");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.InvoiceLine", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<int>("InvoiceId")
                        .HasColumnType("integer")
                        .HasColumnName("invoice_id");

                    b.Property<decimal>("LineTotal")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("line_total");

                    b.Property<string>("PartName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("part_name");

                    b.Property<int>("Quantity")
                        .HasColumnType("integer")
                        .HasColumnName("quantity");

                    b.Property<string>("Sku")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("sku");

                    b.Property<decimal>("UnitPrice")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("unit_price");

                    b.HasKey("Id");

                    b.HasIndex("InvoiceId")
                        .HasDatabaseName("ix_invoice_lines_invoice_id");

                    b.ToTable("invoice_lines", null, t =>
                        {
                            t.HasCheckConstraint("ck_invoice_lines_values", "quantity > 0 AND unit_price >= 0 AND line_total = quantity * unit_price");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Payment", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<decimal>("Amount")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("amount");

                    b.Property<int>("InvoiceId")
                        .HasColumnType("integer")
                        .HasColumnName("invoice_id");

                    b.Property<DateTime>("PaidAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("paid_at");

                    b.Property<int>("StaffAccountId")
                        .HasColumnType("integer")
                        .HasColumnName("staff_account_id");

                    b.HasKey("Id");

                    b.HasIndex("InvoiceId")
                        .HasDatabaseName("ix_payments_invoice_id");

                    b.HasIndex("PaidAt")
                        .HasDatabaseName("ix_payments_paid_at");

                    b.HasIndex("StaffAccountId")
                        .HasDatabaseName("ix_payments_staff_account_id");

                    b.ToTable("payments", null, t =>
                        {
                            t.HasCheckConstraint("ck_payments_amount_positive", "amount > 0");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairApproval", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<decimal>("Amount")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("amount");

                    b.Property<DateTime>("ApprovedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("approved_at");

                    b.Property<string>("Note")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("note");

                    b.Property<int>("RepairOrderId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_order_id");

                    b.Property<int>("StaffAccountId")
                        .HasColumnType("integer")
                        .HasColumnName("staff_account_id");

                    b.HasKey("Id");

                    b.HasIndex("StaffAccountId")
                        .HasDatabaseName("ix_repair_approvals_staff_account_id");

                    b.HasIndex("RepairOrderId", "ApprovedAt")
                        .HasDatabaseName("ix_repair_approvals_repair_approved_at");

                    b.ToTable("repair_approvals", null, t =>
                        {
                            t.HasCheckConstraint("ck_repair_approvals_amount_non_negative", "amount >= 0");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairOrder", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<string>("CancellationReason")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("cancellation_reason");

                    b.Property<DateTime?>("CancelledAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("cancelled_at");

                    b.Property<DateTime?>("CompletedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("completed_at");

                    b.Property<DateTime?>("DeliveredAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("delivered_at");

                    b.Property<int>("DeviceId")
                        .HasColumnType("integer")
                        .HasColumnName("device_id");

                    b.Property<string>("Diagnosis")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("diagnosis");

                    b.Property<decimal?>("EstimatedCost")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("estimated_cost");

                    b.Property<DateTime?>("InvoicedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("invoiced_at");

                    b.Property<decimal>("LaborCost")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("numeric(12,3)")
                        .HasDefaultValue(0m)
                        .HasColumnName("labor_cost");

                    b.Property<DateTime>("ReceivedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("received_at");

                    b.Property<string>("RepairNumber")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("repair_number")
                        .HasDefaultValueSql("'R-' || lpad(nextval('repair_number_seq')::text, 6, '0')");

                    b.Property<string>("ReportedIssue")
                        .IsRequired()
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)")
                        .HasColumnName("reported_issue");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("status");

                    b.Property<int?>("TechnicianId")
                        .HasColumnType("integer")
                        .HasColumnName("technician_id");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("updated_at");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("DeviceId")
                        .IsUnique()
                        .HasDatabaseName("ux_repair_orders_active_device")
                        .HasFilter("status NOT IN ('Delivered', 'Cancelled')");

                    b.HasIndex("RepairNumber")
                        .IsUnique()
                        .HasDatabaseName("ux_repair_orders_repair_number");

                    b.HasIndex("TechnicianId")
                        .HasDatabaseName("ix_repair_orders_technician_id");

                    b.ToTable("repair_orders", null, t =>
                        {
                            t.HasCheckConstraint("ck_repair_orders_cancelled_has_reason", "status <> 'Cancelled' OR (cancellation_reason IS NOT NULL AND cancelled_at IS NOT NULL)");

                            t.HasCheckConstraint("ck_repair_orders_completed_has_date", "status <> 'Completed' OR completed_at IS NOT NULL");

                            t.HasCheckConstraint("ck_repair_orders_costs_non_negative", "estimated_cost IS NULL OR estimated_cost >= 0");

                            t.HasCheckConstraint("ck_repair_orders_delivered_state", "status <> 'Delivered' OR (delivered_at IS NOT NULL AND invoiced_at IS NOT NULL)");

                            t.HasCheckConstraint("ck_repair_orders_invoiced_state", "invoiced_at IS NULL OR status IN ('Completed', 'Delivered')");

                            t.HasCheckConstraint("ck_repair_orders_labor_non_negative", "labor_cost >= 0");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairPart", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<int>("QuantityConsumed")
                        .HasColumnType("integer")
                        .HasColumnName("quantity_consumed");

                    b.Property<int>("QuantityReturned")
                        .HasColumnType("integer")
                        .HasColumnName("quantity_returned");

                    b.Property<int>("RepairOrderId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_order_id");

                    b.Property<int>("SparePartId")
                        .HasColumnType("integer")
                        .HasColumnName("spare_part_id");

                    b.Property<decimal>("UnitPurchasePrice")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("unit_purchase_price");

                    b.Property<decimal>("UnitSellingPrice")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("unit_selling_price");

                    b.HasKey("Id");

                    b.HasIndex("SparePartId")
                        .HasDatabaseName("ix_repair_parts_spare_part_id");

                    b.HasIndex("RepairOrderId", "SparePartId")
                        .IsUnique()
                        .HasDatabaseName("ux_repair_parts_repair_part");

                    b.ToTable("repair_parts", null, t =>
                        {
                            t.HasCheckConstraint("ck_repair_parts_prices_non_negative", "unit_selling_price >= 0 AND unit_purchase_price >= 0");

                            t.HasCheckConstraint("ck_repair_parts_quantities", "quantity_consumed > 0 AND quantity_returned >= 0 AND quantity_returned <= quantity_consumed");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairStatusHistory", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("ChangedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("changed_at");

                    b.Property<string>("FromStatus")
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("from_status");

                    b.Property<string>("Note")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("note");

                    b.Property<int>("RepairOrderId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_order_id");

                    b.Property<int>("StaffAccountId")
                        .HasColumnType("integer")
                        .HasColumnName("staff_account_id");

                    b.Property<string>("ToStatus")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("to_status");

                    b.HasKey("Id");

                    b.HasIndex("StaffAccountId")
                        .HasDatabaseName("ix_repair_status_history_staff_account_id");

                    b.HasIndex("RepairOrderId", "ChangedAt")
                        .HasDatabaseName("ix_repair_status_history_repair_changed_at");

                    b.ToTable("repair_status_history", (string)null);
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.SparePart", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<string>("Category")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)")
                        .HasColumnName("category");

                    b.Property<int>("MinStock")
                        .HasColumnType("integer")
                        .HasColumnName("min_stock");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("name");

                    b.Property<decimal>("PurchasePrice")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("purchase_price");

                    b.Property<int>("Quantity")
                        .HasColumnType("integer")
                        .HasColumnName("quantity");

                    b.Property<decimal>("SellingPrice")
                        .HasColumnType("numeric(12,3)")
                        .HasColumnName("selling_price");

                    b.Property<string>("Sku")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("sku");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("updated_at");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("Category")
                        .HasDatabaseName("ix_spare_parts_category");

                    b.HasIndex("Sku")
                        .IsUnique()
                        .HasDatabaseName("ux_spare_parts_sku");

                    b.ToTable("spare_parts", null, t =>
                        {
                            t.HasCheckConstraint("ck_spare_parts_min_stock_non_negative", "min_stock >= 0");

                            t.HasCheckConstraint("ck_spare_parts_prices_non_negative", "purchase_price >= 0 AND selling_price >= 0");

                            t.HasCheckConstraint("ck_spare_parts_quantity_non_negative", "quantity >= 0");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.StaffAccount", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<string>("DisplayName")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("display_name");

                    b.Property<int>("Iterations")
                        .HasColumnType("integer")
                        .HasColumnName("iterations");

                    b.Property<byte[]>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("bytea")
                        .HasColumnName("password_hash");

                    b.Property<byte[]>("PasswordSalt")
                        .IsRequired()
                        .HasColumnType("bytea")
                        .HasColumnName("password_salt");

                    b.Property<string>("PhoneNumber")
                        .IsRequired()
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)")
                        .HasColumnName("phone_number");

                    b.Property<byte[]>("ProfilePhoto")
                        .HasColumnType("bytea")
                        .HasColumnName("profile_photo");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("PhoneNumber")
                        .IsUnique()
                        .HasDatabaseName("ux_staff_accounts_phone_number");

                    b.ToTable("staff_accounts", null, t =>
                        {
                            t.HasCheckConstraint("ck_staff_accounts_phone_number", "phone_number ~ '^09[1-4][0-9]{7}$'");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.StockMovement", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<int>("QuantityDelta")
                        .HasColumnType("integer")
                        .HasColumnName("quantity_delta");

                    b.Property<string>("Reason")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("reason");

                    b.Property<int?>("RepairOrderId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_order_id");

                    b.Property<int?>("RepairPartId")
                        .HasColumnType("integer")
                        .HasColumnName("repair_part_id");

                    b.Property<int>("SparePartId")
                        .HasColumnType("integer")
                        .HasColumnName("spare_part_id");

                    b.Property<int>("StaffAccountId")
                        .HasColumnType("integer")
                        .HasColumnName("staff_account_id");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("type");

                    b.HasKey("Id");

                    b.HasIndex("RepairOrderId")
                        .HasDatabaseName("ix_stock_movements_repair_order_id");

                    b.HasIndex("RepairPartId")
                        .HasDatabaseName("ix_stock_movements_repair_part_id");

                    b.HasIndex("StaffAccountId");

                    b.HasIndex("SparePartId", "CreatedAt")
                        .HasDatabaseName("ix_stock_movements_spare_part_created_at");

                    b.ToTable("stock_movements", null, t =>
                        {
                            t.HasCheckConstraint("ck_stock_movements_delta_non_zero", "quantity_delta <> 0");
                        });
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Technician", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityAlwaysColumn(b.Property<int>("Id"));

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("full_name");

                    b.Property<string>("Phone")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("phone");

                    b.Property<string>("Specialization")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("specialization");

                    b.Property<uint>("xmin")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id");

                    b.HasIndex("FullName")
                        .HasDatabaseName("ix_technicians_full_name");

                    b.ToTable("technicians", (string)null);
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Device", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.Customer", "Customer")
                        .WithMany("Devices")
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Customer");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Invoice", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.RepairOrder", "RepairOrder")
                        .WithOne()
                        .HasForeignKey("RepairDesk.DataAccess.Entities.Invoice", "RepairOrderId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("RepairOrder");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.InvoiceLine", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.Invoice", null)
                        .WithMany("Lines")
                        .HasForeignKey("InvoiceId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Payment", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.Invoice", null)
                        .WithMany("Payments")
                        .HasForeignKey("InvoiceId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.StaffAccount", null)
                        .WithMany()
                        .HasForeignKey("StaffAccountId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairApproval", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.RepairOrder", null)
                        .WithMany("Approvals")
                        .HasForeignKey("RepairOrderId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.StaffAccount", null)
                        .WithMany()
                        .HasForeignKey("StaffAccountId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairOrder", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.Device", "Device")
                        .WithMany()
                        .HasForeignKey("DeviceId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.Technician", null)
                        .WithMany()
                        .HasForeignKey("TechnicianId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.Navigation("Device");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairPart", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.RepairOrder", null)
                        .WithMany("Parts")
                        .HasForeignKey("RepairOrderId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.SparePart", "SparePart")
                        .WithMany()
                        .HasForeignKey("SparePartId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("SparePart");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairStatusHistory", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.RepairOrder", null)
                        .WithMany("StatusHistory")
                        .HasForeignKey("RepairOrderId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.StaffAccount", null)
                        .WithMany()
                        .HasForeignKey("StaffAccountId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.StockMovement", b =>
                {
                    b.HasOne("RepairDesk.DataAccess.Entities.RepairOrder", null)
                        .WithMany()
                        .HasForeignKey("RepairOrderId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("RepairDesk.DataAccess.Entities.RepairPart", "RepairPart")
                        .WithMany()
                        .HasForeignKey("RepairPartId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("RepairDesk.DataAccess.Entities.SparePart", null)
                        .WithMany("Movements")
                        .HasForeignKey("SparePartId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("RepairDesk.DataAccess.Entities.StaffAccount", null)
                        .WithMany()
                        .HasForeignKey("StaffAccountId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("RepairPart");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Customer", b =>
                {
                    b.Navigation("Devices");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.Invoice", b =>
                {
                    b.Navigation("Lines");

                    b.Navigation("Payments");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.RepairOrder", b =>
                {
                    b.Navigation("Approvals");

                    b.Navigation("Parts");

                    b.Navigation("StatusHistory");
                });

            modelBuilder.Entity("RepairDesk.DataAccess.Entities.SparePart", b =>
                {
                    b.Navigation("Movements");
                });
#pragma warning restore 612, 618
        }
    }
}
