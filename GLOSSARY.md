# RepairDesk

A single PC/laptop repair center: devices are received, diagnosed, quoted, repaired, billed and handed back to customers.

## Language

### Repair

**Repair Order**:
One engagement to fix one Device, from reception to Delivery or Cancellation. Identified by a generated Repair Number.
_Avoid_: Ticket, job, case

**Active Repair**:
A Repair Order not yet Delivered or Cancelled. Completed but undelivered still counts. A Device has at most one.
_Avoid_: Open repair, pending repair

**Technician Active Orders**:
Assigned Repair Orders in Received, Diagnosing, AwaitingApproval or InProgress. The technician count stops at Completion. The center's Active Repair count includes Completed orders until Delivery.

**Reported Issue**:
The customer's complaint in free text, recorded at reception.
_Avoid_: Fault, problem description

**Diagnosis**:
The technician's free-text finding, required before the quote goes to the customer.

**Estimate**:
The overall quoted cost put to the customer for approval. Not an invoice line.
_Avoid_: Quote amount, offer

**Approval**:
Staff's recorded confirmation that the customer accepts a stated amount. Approvals accumulate as history; the latest one governs billing. The first Approval is always for exactly the Estimate.
_Avoid_: Consent, sign-off

**Reapproval**:
A new Approval recorded because the Invoice total (after Discount) would exceed the latest approved amount. Required before the Invoice is created, not before Completion.

**Reopening**:
Moving a Completed Repair Order back to InProgress, with a reason, before any Invoice exists.

**Cancellation**:
Terminal closure of a Repair Order before Completion, with a mandatory reason. No refund.

**Labor Cost**:
The actual service charge, excluding parts.

**Actual Cost**:
Labor Cost plus Part Usage at saved selling prices, less Discount.

### Inventory

**Spare Part**:
A catalogued item (unique SKU) with prices, current stock and minimum threshold.
_Avoid_: Component, product, item

**Stock Movement**:
An auditable change to a Spare Part's quantity: Stock In, Repair Consumption, Return or Adjustment. Opening balance is a Stock In.

**Part Usage**:
A Repair Order's consumption of a Spare Part, holding quantity and the selling-price snapshot at consumption time.

**Return**:
Physically restoring unused Part Usage quantity to stock, during InProgress or on Cancellation. Quantity not returned remains consumed (a business loss, never invoiced after Cancellation).

### Billing

**Invoice**:
The immutable bill for one Repair Order, created after Completion; creation is finalization. Snapshots labor, part lines and Discount.
_Avoid_: Bill, receipt

**Discount**:
A reduction set when the Invoice is created; cannot exceed the subtotal.

**Payment**:
A positive amount collected against an Invoice at a point in time; never exceeds the outstanding balance.

**Outstanding Balance**:
Invoice total minus the sum of Payments.
_Avoid_: Remaining, debt

**Customer Activity (حركة الزبائن)**:
The report that finds a Customer by name and shows their Invoices, total paid and total Outstanding Balance. Staff can select individual Invoices or all of them for printing or PDF export.

**Delivery**:
Handing the Device back to the customer; allowed only once an Invoice exists and the Outstanding Balance is zero.
_Avoid_: Pickup, handover

### People

**Customer**:
The person who owns Devices and requests Repair Orders. Not an application user.
_Avoid_: Client

**Device**:
A customer-owned computer or peripheral, identified by type, brand, model and optional serial number.

**Technician**:
A business record of a repair worker; not necessarily a login account.
_Avoid_: Engineer, mechanic

**Staff**:
The center employees who log in and operate the application.
_Avoid_: User, operator, admin

**Staff Account**:
The identity a Staff member uses to sign in with a phone number and password. Its profile includes a display name and an optional profile photo.
_Avoid_: Technician profile, customer account
