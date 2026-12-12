# Stock quantity and invoice paid amount are stored, with xmin optimistic concurrency

`SparePart.Quantity` and `Invoice.PaidAmount` are stored columns changed only by entity methods that also append the matching `StockMovement` or `Payment` row, guarded by `xmin` and check constraints (`Quantity >= 0`, `0 <= PaidAmount <= Total`). Concurrent writers conflict and the loser gets an Arabic conflict message with fresh data, never a blind retry. Deriving balances by summing child rows would not serialize competing writers under Read Committed. Tests assert stored balances equal the sum of movements and payments.

Rejected: conditional `ExecuteUpdate` (bypasses entity behavior) and row locks (`FOR UPDATE`).
