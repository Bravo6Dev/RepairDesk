# RepairDesk — Project Reference

## 1. Product and scope
RepairDesk is a medium-sized university desktop application for a single PC/laptop repair center. It manages the device journey from reception through diagnosis, customer approval, repair, billing and handover. Demonstrate EF Core relationships, LINQ queries, real business behavior and useful reports. Arabic RTL UI, Libyan dinar (LYD). See `technical-requirements.md` for implementation constraints. This is a business reference, not a prescribed database schema or ticket list.

## 2. Actors and access
Simple login for center staff; no complex authorization or role management. Staff register customers/devices, manage repairs, record technician findings and customer approval, manage stock, issue invoices, record payments and deliver devices. Technicians are business records, not necessarily separate login accounts. No salaries/attendance. Customer is not an application user; approval is recorded by staff, not via an external customer portal.

### Account settings
Staff can view and edit only their own Staff Account in Settings.

- Personal information (المعلومات الشخصية) includes an editable display name, sign-in phone number and optional profile photo. The account creation date is read-only. Changing the phone number requires the current password. The new number is used at the next sign-in. Historical records continue to show the current display name.
- Security (الأمان) provides a separate password change form. Staff must enter the correct current password and confirm a different new password. A successful change keeps the current session signed in.

Email, application preferences and center-wide settings are outside this page's scope.

### Navigation

The right sidebar opens Dashboard, Receive Device, Repair Orders, Customers, Inventory, Technicians and Reports in that order. The staff profile groups Settings, logout and the sidebar collapse control. Returning from a detail page restores the list's search, filters, selection and scroll position.

## 3. Modules and information

### Customers
Full name and phone required; email, address and notes optional; creation timestamp automatic. Add, edit, list/search and view related devices and repair history. A customer may own many devices. Prevent deletion when historical repair records depend on the customer; do not cascade-delete history. Choose safe handling of customer records that have devices but no repairs.

### Devices
Belong to one customer; device type, brand and model required; serial number and notes optional. Types cover computers and peripherals (Desktop, Laptop, Monitor, Printer, Other are the initial examples). Device can have many repairs over time, but at most one active repair at any given time. Prevent deletion that destroys repair history.

### Technicians
Full name, phone, specialization required. No `IsActive` property. One technician per repair; may be unassigned initially but must be assigned before repair begins. Prevent deleting technicians with associated repair records. The technician list shows active orders and completions this month. The technician page shows assigned orders and weekly completions for the current month. Technician active orders are assigned orders in Received, Diagnosing, AwaitingApproval or InProgress. The center-wide Active Repair count also includes Completed orders until delivery.

### Repair orders

Reception opens as a full page. Staff can find an existing customer and pick one of their devices, or register a new customer or device in the same flow. Opening reception from a customer's device pre-fills those selections.
Unique generated order number, device, optional initial technician, reported issue, diagnosis, estimated cost, labor cost, status, received/completed/delivered timestamps, notes. Keep status history and customer approval evidence. Reported issue is required free text describing the customer's complaint. Diagnosis is nullable free text initially, required before awaiting approval; no separate fault catalog. A 2,000-character issue limit was suggested and can be adopted or documented otherwise. Estimated cost is the overall quote approved by the customer, not an invoice line. Labor cost is the actual service charge excluding parts. Actual cost is labor plus consumed parts at their saved selling prices, less applicable discount. Costs use decimal.

## 4. Repair lifecycle

| Status | Meaning / next step |
|---|---|
| Received | Device accepted; reported issue recorded. Move to Diagnosing. |
| Diagnosing | Record technical diagnosis and estimated cost; move to AwaitingApproval when ready. |
| AwaitingApproval | Customer approves quote before repair; staff records approval. May cancel if customer declines. |
| InProgress | Technician performs repair; record parts used and labor cost. |
| Completed | Work finished; record completion date; prepare invoice. Still active until delivered or otherwise legitimately closed. |
| Delivered | Device handed over after invoice fully settled; record delivery date. Terminal, immutable. |
| Cancelled | Request cancelled with recorded reason. Terminal. |

Business rules:
- No repair without recorded customer approval and assigned technician; no arbitrary skipping of stages. Every status transition records timestamp and old/new state; initial receipt can also be recorded.
- If actual final cost exceeds the approved estimate, obtain and record new customer approval before invoice finalization. Design a simple way to represent reapproval without losing the original quote/approval or allowing unapproved work to be billed; exact state transition strategy is delegated.
- No editing delivered orders or deleting completed repair history. Cancellation requires reason. Preserve history; prefer not to hard-delete repair orders. Cancellation with consumed parts must distinguish physically returned stock from parts actually consumed; never silently manufacture inventory.
- Exact allowed cancellation stages, cost-free/no-fix cases and handling already consumed nonreturnable parts or already issued invoices are not explicitly settled. Keep the default scope simple: cancellation before invoicing/delivery, reconcile eligible returns atomically, no refund workflow. Document any further policy or raise it if it materially changes business behavior.

Example: receive laptop that won't power on → diagnose faulty SSD → quote 300 LYD → record customer approval → assign technician/start repair → consume SSD (180 LYD) and cable (20 LYD), labor 100 LYD → complete → issue 300 LYD invoice → collect payment(s) → deliver.

## 5. Spare parts and inventory
Maintain name, unique SKU, category, purchase price, selling price, current stock quantity and minimum stock threshold. List/search, add/edit descriptive and pricing data, show low stock. Do not expose direct stock quantity edits through general part editing.

Record stock movements: Stock In, Repair Consumption, Return, Adjustment. Store enough information to audit quantity change, timestamp, reason/type and linked repair/usage when relevant. Opening balance is a movement. Current quantity is stored and must match the sum of movements. Quantities are whole units; prevent negative stock and consumption above availability. Use transactions/concurrency protections from technical reference.

Link used parts to repair orders through explicit usage records containing quantity and historical selling price (and purchase-price snapshot if needed for cost analytics). Later catalog price edits must not alter historical invoice totals. Returned quantities cannot exceed eligible usage. Keep movements and related changes atomic. No suppliers, purchasing workflow, multiple warehouses or stock reservations required.

## 6. Invoices and payments
One invoice per repair, issued after repair completion. Invoice includes labor, consumed parts and optional discount. Preserve finalized amounts and line details so subsequent catalog changes cannot alter invoice history. Calculate subtotal = labor + sum(quantity × saved unit selling price); total = subtotal − discount; outstanding = total − sum(payments). Discount cannot exceed subtotal; no negative monetary totals. Support full or partial payment with timestamp and amount; payment must be positive and cannot exceed outstanding balance. Payment status is Unpaid, PartiallyPaid or Paid (zero-total invoice is settled). No delivery until invoice exists and outstanding balance is zero. No edits to finalized financial records that invalidate historical payments; refunds/credit notes are out of scope. Exact invoice number format and optional payment method are delegated choices.

## 7. Dashboard and reports
The dashboard shows Active Repairs, Awaiting Approval, In Progress and Ready for Delivery. Each count opens its matching orders filter. A delivered-devices chart shows the last seven days or the months of the current year, including zero-count periods. The dashboard also shows the latest five orders. Dashboard and reports use live database queries and Africa/Tripoli date boundaries.

Report requirements (Arabic RTL and date/filter options where meaningful):

| Report | Data / expected LINQ demonstration |
|---|---|
| Revenue by period | Payment dates, totals and time grouping; Where, GroupBy, Sum |
| Outstanding invoices | Invoice totals, collected amounts, remaining balance; Where, Sum |
| Customer Activity | Search by customer name with alef variants normalized. Show the selected customer's invoices, count, total paid and outstanding balance. Select individual invoices or all for output. |
| Technician performance | Active orders received in the period, completions and deliveries by their own dates; GroupBy, Count |
| Most-used parts | Net used quantities and value at saved selling prices; GroupBy, Sum, OrderByDescending |
| Low stock | Available quantity at/below threshold; Where, OrderBy |

All six reports and issued repair invoices support preview, printing and PDF export with embedded RDLC layouts in Arabic A4 portrait. The billing tab and Customer Activity share the itemized invoice layout. Each invoice starts on a new page when printing or exporting a batch. Query DTOs and services stay independent of rendering. See [the reporting decision](adr/0003-rdlc-reporting.md).

## 8. Conceptual relationships (not final schema)
- Customer 1 → many Devices; Device 1 → many RepairOrders.
- Technician 1 → many RepairOrders; assignment optional initially.
- RepairOrder 1 → many RepairStatusHistory entries.
- RepairOrder many ↔ many SpareParts through RepairOrderPart usage entity carrying quantity and price.
- RepairOrder 1 → zero or one Invoice; Invoice 1 → many Payments.
- SparePart 1 → many StockMovements; repair-related movements link back to their source as needed.
- Authentication, approval history, invoice snapshots and categories may require additional fields/entities; choose the simplest adequate model. These are logical relationships, not a mandatory fixed count of tables.

## 9. Out of scope
Complex RBAC, payroll, attendance, suppliers/purchase orders, multiple branches/warehouses, SMS/WhatsApp, customer portal, warranties, financial refunds, accounting ledger, mobile/web/API, cloud infrastructure. No unnecessary enterprise features.

## 10. Acceptance scenarios
- Register customer and device, create and search repair, show customer/device history.
- Reject second active repair for same device even under concurrent submissions; permit new repair after terminal closure.
- Prevent start without diagnosis/approved estimate/technician; reject invalid transitions and preserve status history.
- Consume stock and show corresponding usage and movement; competing attempts for last unit cannot both succeed; failure leaves no partial writes.
- Preserve usage price after catalog price change; return eligible stock without exceeding original consumption.
- Complete repair, require reapproval for excess cost, issue exactly one invoice with correct calculations.
- Record partial payment, reject overpayment including concurrent submissions, block delivery until fully paid, then prevent delivered-order mutation.
- Display accurate dashboard and filtered report data from seeded and newly created records. Verify Arabic/RTL workflows on Windows.

## 11. Agent handoff
The business scope above and technical baseline are approved; exact schema, entity API, UI screen breakdown, implementation order and package versions are delegated. Do not reopen settled decisions without a concrete blocker. Distinguish assumptions from requirements, especially cancellation edge cases and reporting engine. Start with a concise design/implementation plan and implement against both references. Keep the project medium-sized and demonstrable; favor simple, correct implementation over enterprise abstraction.
