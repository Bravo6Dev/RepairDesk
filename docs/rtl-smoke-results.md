# Manual RTL smoke results

Nothing below is claimed as passed unless a human ran it on Windows and ticked it. "Not run" means the item was never exercised; the code builds, but no one has opened these screens yet.

## Slice 1: Customers and devices

Screens: navigation item "العملاء" (`CustomersPage`), `CustomerEditForm`, `CustomerDetailsForm`, `DeviceEditForm`. Controls: native `TextBox`, `ComboBox`, `DataGridView` and `MessageBox` (per `rtl-spike.md`), AntdUI `Button`. The forms are built in code (no `.Designer.cs`), so the Visual Studio designer is not applicable to them.

| Check | Result |
|---|---|
| Customers page opens from the right-side navigation, shows the empty state when there are no customers | Not run |
| Grid column order is right-to-left (name rightmost); Arabic and Latin/digit cells align correctly | Not run |
| Type Arabic and mixed Arabic/Latin (name, phone, serial `SN-9F2K-001`) in the search box and in the edit forms; caret and selection behave | Not run |
| Search by name, phone, device serial; Enter in the search box searches | Not run |
| Add, edit and delete a customer; stale-edit and refusal messages appear in Arabic, right-aligned | Not run |
| Customer details: devices grid, repair history of the selected device, empty states | Not run |
| Device type `ComboBox` list and selection in RTL | Not run |
| Delete a customer who has devices: Arabic refusal; delete the device first, then the customer: succeeds | Not run |
| Delete a device that has repairs: Arabic refusal (needs a repair row until slice 4 adds reception) | Not run |
| Double-submit guard (button loading state, window not closable while saving) | Not run |
| Resize the dialogs and the main window; DPI 125% and 150% | Not run |

## Slice 2: Technicians

Screens: navigation item "الفنيون" (`TechniciansPage`) and `TechnicianEditForm`. Controls: native `TextBox` and `DataGridView`, AntdUI `Button`, a plain `Label` for the workload placeholder. Both are built in code (no `.Designer.cs`). The workload panel shows only the assigned count; active, completed and average duration are placeholders until the repair lifecycle slices.

| Check | Result |
|---|---|
| Technicians page opens from the right-side navigation, shows the empty state when there are no technicians | Not run |
| Grid column order is right-to-left (name rightmost); Arabic and digit cells align correctly | Not run |
| Type Arabic and mixed Arabic/Latin in the search box and the edit form; caret and selection behave | Not run |
| Search by name, phone, specialization; Enter in the search box searches | Not run |
| Add, edit (also by double-click) and delete a technician; stale-edit and refusal messages appear in Arabic, right-aligned | Not run |
| Delete a technician who has repairs: Arabic refusal (needs a repair row until slice 4 adds reception) | Not run |
| Workload panel: right-aligned Arabic text, placeholders "-", updates when the selection changes | Not run |
| Double-submit guard (button loading state, window not closable while saving) | Not run |
| Resize the dialog and the main window; DPI 125% and 150% | Not run |

## Slice 3: Inventory

Screens: navigation item "المخزون" (`InventoryPage`), `SparePartEditForm`, `StockChangeForm` (stock in and adjustment), `MovementsForm`. Controls: native `TextBox`, `NumericUpDown` (prices with 3 decimals, whole-number quantities), `CheckBox`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). `NumericUpDown` and `CheckBox` were not part of the slice 0 spike, so their RTL behavior is unknown until a human runs the checks below. Low-stock rows show quantity and status in red.

| Check | Result |
|---|---|
| Inventory page opens from the right-side navigation, shows the empty state when there are no parts | Not run |
| Grid column order is right-to-left (name rightmost); Arabic, SKU (`SSD-512`) and digit cells align correctly | Not run |
| Type Arabic and mixed Arabic/Latin (name, SKU) in the search box and the edit form; caret and selection behave | Not run |
| `NumericUpDown` (prices, quantities): digits, caret, spinner arrows and typing a negative adjustment in RTL | Not run |
| Search by name, SKU, category; "المنخفضة فقط" checkbox toggles and filters; Enter in the search box searches | Not run |
| Add a part with an opening quantity: it appears with that quantity, and the movements dialog shows one "إدخال" row "رصيد افتتاحي" | Not run |
| Edit (also by double-click): quantity is not editable; duplicate SKU message appears in Arabic | Not run |
| Stock in and adjustment: quantity updates; adjustment without a reason or below zero shows an Arabic refusal | Not run |
| Movements dialog: newest first, "+n"/"-n" deltas, empty state | Not run |
| Delete a part without movements succeeds; delete a part with movements shows the Arabic refusal | Not run |
| Stale edit (change the same part from two windows): Arabic conflict message, data reloaded | Not run |
| Double-submit guard (button loading state, window not closable while saving) | Not run |
| Resize the dialogs and the main window; DPI 125% and 150% | Not run |
