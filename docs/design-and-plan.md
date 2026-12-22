# RepairDesk: Design and Implementation Plan

Status: proposed, awaiting review. No implementation beyond the empty scaffold exists.
Inputs: `technical-requirements.md`, `project-reference.md`, `GLOSSARY.md`, ADR 0001 and 0002, and the grilling decisions Q1 to Q27 (all accepted).

## 1. Architecture arrangement

`Business -> DataAccess`, `Presentation -> Business` (and `DataAccess` at the composition root only).
Entities, `RepairDbContext`, configurations and migrations live in `RepairDesk.DataAccess`. Business services take `RepairDbContext` directly through DI (via `IDbContextFactory<RepairDbContext>`, one short-lived context per operation). No repository, no interfaces unless a test needs one. Rationale: the second option in section 2 of the technical requirements; avoids a persistence abstraction EF Core already provides.

Business owns services, DTOs, `BusinessRuleException` (Arabic message) and DB-error translation (unique and check violations mapped by constraint name). Time comes from an injected `TimeProvider`.

## 2. Conventions

- Keys: `int` identity (`GENERATED ALWAYS AS IDENTITY`). Table and column names `snake_case` (plural tables).
- Money: `numeric(12,3)`. Assumption: LYD has 3 decimal places (1 dinar = 1000 dirhams). Quantities are `int`, so a line total is exact and no rounding rule is needed. All inputs are validated to 3 decimals.
- Timestamps: `timestamptz`, UTC. Reporting boundaries use `Africa/Tripoli` converted to half-open UTC ranges.
- Enums stored as strings (`HasConversion<string>()`), readable in SQL and in partial-index filters.
- Concurrency: shadow `xmin` (`uint`, column type `xid`, `IsConcurrencyToken`, generated on add or update) on all mutable roots. Roots that must be "touched" (`RepairOrder`, `Invoice`, `SparePart`) also carry `UpdatedAt`, set by their entity methods so that an UPDATE (and therefore a new `xmin`) is always issued.
- Mapping only via `IEntityTypeConfiguration<T>`. Navigations plus explicit FK properties. Delete behavior: Restrict everywhere except owned children (history, approvals, invoice lines) which cascade from their root.

## 3. Schema

| Table | Key columns and constraints |
|---|---|
| `staff_accounts` | display_name, phone_number (unique local Libyan mobile), password_hash, password_salt, iterations, created_at |
| `customers` | full_name, phone (index), email, address, notes, created_at; xmin |
| `devices` | customer_id FK Restrict, type (enum), brand, model, serial_number (index), notes; xmin |
| `technicians` | full_name, phone, specialization; xmin |
| `spare_parts` | name, sku (unique), category (index), purchase_price, selling_price, quantity, min_stock, updated_at; CHECK quantity >= 0, prices >= 0, min_stock >= 0; xmin |
| `stock_movements` | spare_part_id FK, type (StockIn, RepairConsumption, Return, Adjustment), quantity_delta (CHECK <> 0), reason, repair_order_id FK null, repair_part_id FK null, staff_account_id FK, created_at |
| `repair_orders` | repair_number (unique, from sequence), device_id FK Restrict, technician_id FK null Restrict, reported_issue (2000), diagnosis, estimated_cost, labor_cost, status, received_at, completed_at, delivered_at, cancelled_at, cancellation_reason, invoiced_at, notes, updated_at; partial UNIQUE (device_id) WHERE status NOT IN ('Delivered','Cancelled'); CHECKs: costs >= 0; cancelled has reason; xmin |
| `repair_status_history` | repair_order_id FK Cascade, from_status null, to_status, changed_at, note, staff_account_id FK |
| `repair_approvals` | repair_order_id FK Cascade, amount (CHECK >= 0), approved_at, note, staff_account_id FK |
| `repair_parts` | repair_order_id FK, spare_part_id FK Restrict, quantity_consumed, quantity_returned, unit_selling_price, unit_purchase_price; UNIQUE (repair_order_id, spare_part_id); CHECK 0 <= returned <= consumed, consumed > 0 |
| `invoices` | invoice_number (unique, from sequence), repair_order_id (UNIQUE, FK Restrict), labor_amount, subtotal, discount, total, paid_amount, issued_at; CHECKs: discount <= subtotal, total = subtotal - discount, 0 <= paid_amount <= total; xmin |
| `invoice_lines` | invoice_id FK Cascade, part_name, sku, quantity (> 0), unit_price, line_total (copied values, no FK to spare_parts) |
| `payments` | invoice_id FK Restrict, amount (CHECK > 0), paid_at, staff_account_id FK |

Sequences: `repair_number_seq`, `invoice_number_seq` (formatted `R-000123`, `INV-000123`).
Part consumption price snapshot (`unit_selling_price`) is fixed on first consumption of that part for that repair. Invoice lines copy `repair_parts` at invoice creation.

## 4. Domain model (behavior-rich, private setters)

- `Customer`: `Create`, `Update`.
- `Device`: `Create`, `Update`.
- `Technician`: `Create`, `Update`.
- `SparePart`: `Create` (with opening-balance movement), `UpdateDetails`, `StockIn`, `Consume(qty, repair, staff)`, `Return(qty, repair, staff)`, `Adjust(delta, reason, staff)`, `IsLowStock`.
- `RepairOrder`: `Receive` (factory, writes first history), `AssignTechnician`, `RecordDiagnosis`, `SendForApproval`, `ApproveEstimate(amount, note)` (to InProgress; needs diagnosis and technician), `RecordReapproval`, `ConsumePart`/`ReturnPart` (InProgress only, uninvoiced), `SetLaborCost`, `Complete`, `Reopen(reason)` (Completed to InProgress, uninvoiced, clears `CompletedAt`), `Cancel(reason, returns)`, `MarkInvoiced`, `Deliver` (needs invoice paid in full). Read-only `StatusHistory`, `Approvals`, `Parts`. `ActualCostBeforeDiscount` is computed from labor and parts.
- `Invoice`: `Create(repair, discount)` (rejects if actual cost after discount exceeds latest approval), `RecordPayment(amount, staff)`, `Outstanding`, `PaymentStatus`.
- `StaffAccount`: `Create(displayName, phoneNumber, password, createdAtUtc)`, `VerifyPassword`.

Allowed transitions: Received to Diagnosing; Diagnosing to AwaitingApproval; AwaitingApproval to InProgress (approve) or Diagnosing (revise, with reason); InProgress to Completed; Completed to InProgress (reopen, uninvoiced); Completed to Delivered; Received, Diagnosing, AwaitingApproval, InProgress to Cancelled. Everything else is rejected by the entity.

Business services (each opens a context, loads roots, calls entity methods, saves in one transaction, translates errors): `AuthService`, `CustomerService`, `DeviceService`, `TechnicianService`, `InventoryService`, `RepairService`, `BillingService`, `DashboardService`, `ReportQueries`.

## 5. Concurrency boundaries (per ADR 0001 and 0002)

| Operation | Shared boundary |
|---|---|
| Any repair lifecycle change, parts edit, labor edit, cancel, reopen | `RepairOrder` row (loaded, mutated, `UpdatedAt` touched) |
| Consume or return stock | `SparePart` `xmin` plus `RepairOrder` row |
| Invoice creation | `RepairOrder` row (sets `invoiced_at`) plus unique `invoices.repair_order_id` |
| Record payment | `Invoice` `xmin` (`paid_amount` update) |
| Deliver | `RepairOrder` row plus `Invoice` read at its token (bump `UpdatedAt` on both) |
| Second active repair | partial unique index on `repair_orders.device_id` |

`DbUpdateConcurrencyException` is caught in the service, the context is discarded, fresh data is shown with an Arabic conflict message. No blind retry. Constraint violations map to Arabic business errors.

## 6. Remaining assumptions and risks

1. SDK installed is 11.0.101; project targets net10.0. A `global.json` pin to a 10.x SDK is added if one is installed, otherwise the build is verified under 11 with `net10.0` targets and this is documented.
2. Npgsql EF Core 10 package version and its `xmin` mapping API are verified in slice 0 before anything depends on them.
3. The RTL experiments are archived in `rtl-spike.md`. The current shell uses native navigation with AntdUI SVG icons. See `ui-redesign-spec.md` and `rtl-smoke-results.md` for current choices and verification.
4. Presentation uses the approved RDLC engine for printable reports. `ReportQueries` return DTOs only. See [the reporting decision](adr/0003-rdlc-reporting.md).
5. Delivery of a zero-total invoice needs no payment.
6. Repair status values are stored as English identifiers and shown in Arabic through a display mapping in Presentation.

## 7. Implementation plan (vertical slices, each runnable end to end)

| # | Slice | Contents | Done when |
|---|---|---|---|
| 0 | Foundation | Pinned packages, `RepairDbContext`, config scanning, README with `docker run` (loopback port, named volume), connection string via user-secrets or env, first migration, test fixture (per-run database on the same container), first-run account setup + login, RTL main shell with right-side navigation | App starts, migrates, creates the first staff user, logs in and reaches the dashboard |
| 1 | Customers and devices | CRUD, search, history view, restrictive deletes | Delete rules tested against PostgreSQL |
| 2 | Technicians | CRUD, delete restriction, placeholder workload view | Same |
| 3 | Inventory | Parts CRUD, stock in, adjust, movements list, low stock, opening balance | Stored quantity equals movement sum under concurrency |
| 4 | Repair lifecycle | Receive, assign, diagnose, send for approval, approve, revise, cancel, history, partial unique index | Invalid transitions rejected; duplicate active repair rejected |
| 5 | Parts, labor, completion | Consume, return, labor, complete, reopen, cancel with returns, reapproval | Last-unit race and cancel-versus-consume race pass |
| 6 | Billing and delivery | Invoice preview and create, payments, delivery guard, immutability | Overpayment race, duplicate invoice, delivery-versus-payment pass |
| 7 | Dashboard and reports | Dashboard metrics, `ReportQueries` for the eight reports as DTOs and a basic grid view | Numbers match seeded data |
| 8 | Seed, polish, RTL pass | Demo seed command, error and empty states, double-submit guard, README, manual RTL smoke results | Acceptance scenarios in section 10 of the project reference walked through |

Each slice: tests first for entity rules (tdd), integration tests for constraints, then service and UI. Implementation is delegated to the Sonnet 5.5 implementer pane; code review of each slice before merging.

## 8. Verification strategy

**Test environment**: xUnit, real PostgreSQL in the existing Docker container. Each run creates a uniquely named database (migrated), and drops it afterwards. No Testcontainers and no EF InMemory.

**Domain unit tests** (no database): every transition, guard and invariant on `RepairOrder`, `SparePart`, `Invoice`.

**Integration and constraint tests**:
- Migration applies from scratch; model snapshot has no pending changes.
- Each check constraint, FK Restrict and unique index rejects bad data written with raw SQL.
- Cancel with returns: stock, movements, usage and history all commit or none do (fault injected mid-way, then verified rolled back).

**Concurrency tests** (two or more contexts, `Task.WhenAll` released together with a barrier, repeated, for example 50 iterations):
- Two consumptions of the last unit: exactly one succeeds, stock is 0, one movement.
- Concurrent payments exceeding the balance: `paid_amount` never exceeds total; payments sum equals `paid_amount`.
- Two creations of an active repair for one device; two invoice creations for one repair.
- Conflicting transitions (cancel versus approve, cancel versus consume, reopen versus invoice create).
- Delivery versus payment, and delivery versus reopen.
- Stale edit: a second context saving with an old token gets `DbUpdateConcurrencyException`.

**Arabic and RTL** (manual on Windows, results recorded in `docs/rtl-smoke-results.md`; nothing is claimed passed unless it was run): Arabic input and mixed Arabic/Latin identifiers (SKU, serial, repair number), cursor and selection, grid column order and horizontal scroll, dropdowns, date picker, right-side navigation, dialogs, resizing and DPI 100/125/150 percent, designer opens for each form.

**Report and dashboard checks**: the seeded dataset has expected values worked out by hand; month boundaries tested for `Africa/Tripoli` at 23:59 and 00:00 local.
