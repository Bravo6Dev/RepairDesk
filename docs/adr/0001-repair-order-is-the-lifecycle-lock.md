# RepairOrder is the single concurrency boundary for lifecycle operations

Cancellation, reopening, part consumption and return, labor edits, invoice creation and delivery all depend on the repair's status and whether it is invoiced. Each of these loads the `RepairOrder` root and mutates it (bumping a version column if nothing else changed) in the same transaction, so PostgreSQL `xmin` makes competing operations conflict instead of bypassing lifecycle checks. Reading the token alone is not protection. Invoice creation sets `InvoicedAt` on the repair; unique `Invoice.RepairOrderId` is the backstop.

Rejected: locking child rows only, or serializable transactions everywhere (more retries, harder to explain and test).
