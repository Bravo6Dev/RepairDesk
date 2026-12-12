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

## Slice 4: Repair lifecycle

Screens: navigation item "أوامر الإصلاح" (`RepairsPage`), `ReceiveRepairForm` (customer search, device picker, issue), `RepairDetailsForm` (data, technician, diagnosis, estimate, approval, history and approvals grids), `ReasonForm` (revision and cancellation reasons). Controls: native `TextBox` (multiline), `ComboBox` (`DropDownList`), `NumericUpDown` (3 decimals), `CheckBox`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). `ComboBox` and multiline `TextBox` RTL behavior was not part of the earlier spikes. Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| Repairs page opens from the right-side navigation, shows the empty state when there are no repairs | Not run |
| Grid column order is right-to-left (repair number rightmost); Arabic, `R-000123` and date cells align correctly | Not run |
| "النشطة فقط" checkbox toggles and filters; search by number, customer, phone, device, issue; Enter searches | Not run |
| Receive dialog: customer search, customer `ComboBox` and device `ComboBox` open and select in RTL; Arabic issue text, caret and selection | Not run |
| Receive for a customer without devices shows the Arabic notice; second active repair for a device shows the Arabic refusal | Not run |
| Details form: Arabic/Latin mixed text (diagnosis), `NumericUpDown` digits and caret for the estimate and approved amount | Not run |
| Lifecycle buttons per status: start diagnosis, save diagnosis, send for approval, approve, revise, cancel appear only when allowed | Not run |
| Approve without a technician, send without a diagnosis, revise/cancel with a blank reason: Arabic refusal, right-aligned | Not run |
| Reason dialog (revise, cancel): layout, caret, OK refuses a blank reason | Not run |
| Status history and approvals grids: newest at the bottom, Arabic status names, dates, right-to-left column order | Not run |
| Stale action (change the same repair from two windows): Arabic conflict message, details reload | Not run |
| Double-submit guard (buttons disabled while saving, window not closable while saving) | Not run |
| Resize the dialogs and the main window; DPI 125% and 150% | Not run |
| Technicians page: delete a technician who has repairs shows the Arabic refusal (a repair can now be created) | Not run |

## Slice 5: Parts, labor and completion

Screens: `RepairDetailsForm` extended (used-parts grid, labor cost, summary line and reapproval warning, buttons for add part, return part, complete, reopen, new approval), `PartQuantityForm` (consume a part or return unused quantity), `CancelRepairForm` (reason plus an editable per-part "returned quantity" grid), `ReapprovalForm` (amount and note). Controls: native `ComboBox`, `NumericUpDown` (whole numbers and 3 decimals), multiline `TextBox`, `DataGridView` (one editable integer column in the cancel dialog), `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Editing a cell in an RTL `DataGridView` was not part of earlier spikes. Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| Details form of an InProgress repair: parts grid, labor field, summary line and the new buttons lay out without overlap at 900x940; the actions bar wraps correctly | Not run |
| Add part: part `ComboBox` lists only in-stock parts, available quantity updates on selection, quantity above stock shows the Arabic refusal | Not run |
| Used-parts grid: column order is right-to-left, Arabic names, SKU and numbers align; line totals use the saved price after a catalog price edit | Not run |
| Return part: the button is enabled only with a selected line that still has net quantity; quantity above the maximum is refused | Not run |
| Labor `NumericUpDown`: digits, caret and 3 decimals in RTL; save, and complete with unsaved labor saves it first | Not run |
| Complete moves to "مكتمل", shows the completion date; parts and labor buttons disappear; reopen asks for a reason, confirms, and clears the date | Not run |
| Reapproval warning appears when labor plus parts exceed the latest approved amount; the new-approval dialog records it and the warning disappears | Not run |
| Cancel with consumed parts: the return grid cell edit (type a number, Tab, Enter) works in RTL; invalid values show the Arabic message; unreturned parts stay consumed | Not run |
| Stale action from two windows (consume, return, complete, cancel): Arabic conflict message, details reload | Not run |
| Double-submit guard in the part dialog and the details form; window not closable while saving | Not run |
| Resize the dialogs and the main window; DPI 125% and 150% | Not run |

## Slice 6: Billing and delivery

Screens: `InvoiceForm` (opened by the new "الفاتورة" button of `RepairDetailsForm` for Completed repairs and for invoiced Delivered ones): invoice preview with a discount, invoice creation, part-lines grid, payments grid, payment entry and delivery. `RepairDetailsForm` also shows the delivery date. Controls: native `NumericUpDown` (3 decimals), `Label`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| "الفاتورة" button appears only for a Completed repair (and an invoiced Delivered one); the dialog opens and lays out without overlap at 860x800 | Not run |
| Preview before creation: labor, parts total, subtotal, latest approved amount; the total and warning update as the discount changes | Not run |
| Discount above the latest-approval limit disables "إصدار الفاتورة" and shows the Arabic reapproval hint; recording a new approval in the details form then allows it | Not run |
| Create asks for confirmation, then shows the invoice number (`INV-000123`, mixed Latin/digits inside Arabic text) and locks the discount | Not run |
| Lines and payments grids: column order is right-to-left; Arabic part names, SKU and 3-decimal amounts align correctly | Not run |
| Payment `NumericUpDown`: digits and caret in RTL; a partial payment updates paid, outstanding and the status text; an amount above the outstanding balance shows the Arabic refusal | Not run |
| "تسليم الجهاز" stays disabled until the outstanding balance is zero; a zero-total invoice can be delivered without any payment | Not run |
| After delivery the details form shows "تم التسليم" with the delivery date and every action button is gone | Not run |
| Stale action (pay or deliver from two windows): Arabic conflict message, the dialog reloads the current invoice | Not run |
| Double-submit guard (buttons disabled while saving, window not closable while saving) | Not run |
| Resize the dialog; DPI 125% and 150% | Not run |

## Slice 7: Dashboard and reports

Screens: `DashboardPage` (four figure cards, status-distribution grid, twelve-month revenue grid, refresh button) and `ReportsPage` (report selector, optional from/to dates, grouping, repair and customer pickers, result grid and summary line). The "لوحة المعلومات" and "التقارير" navigation entries now open them. Controls: native `ComboBox`, `DateTimePicker` (with the "check box = use this bound" mode, `RightToLeftLayout`), `DataGridView` with columns rebuilt per report, `Label`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Nothing below was run by the implementer: the UI compiles, but no human has opened it. The business figures behind it are covered by integration tests on PostgreSQL, not by these checks.

| Check | Result |
|---|---|
| Dashboard opens from the navigation; the four cards lay out right to left without overlap at 1100x700 and show Arabic captions | Not run |
| Card figures (digits, 3-decimal revenue) read correctly in RTL; the refresh button reloads them | Not run |
| Status-distribution and monthly-trend grids: column order is right to left; Arabic status names and `yyyy-MM` months align | Not run |
| After a payment or a completion in another window, refresh updates the figures | Not run |
| Reports page: report selector lists the eight Arabic names; the option row wraps without overlap and shows only the controls of the chosen report | Not run |
| `DateTimePicker` in RTL: the check box, drop-down calendar and typed date behave; an unchecked bound means open-ended; an end date before the start shows the Arabic message | Not run |
| Each of the eight reports renders in the grid with correct column order, Arabic headers and mixed Latin/digit values (R-000123, INV-000123, SKU) | Not run |
| Empty result shows the Arabic empty-state text; the summary line shows the total for revenue and outstanding invoices | Not run |
| Resize the window; DPI 125% and 150% | Not run |

## Slice 8: Seed, polish and RTL pass

Changes: `--seed-demo` console command (no UI), reports page default date range now the Africa/Tripoli current month, one neutral "no search results" string shared by the list pages. Nothing below was run by the implementer: the UI compiles, but no human has opened it. This is the full-application pass: run it once on Windows after `--seed-demo`, so every screen has data.

| Check | Result |
|---|---|
| `dotnet run --project src/RepairDesk.Presentation -- --seed-demo` on an empty database after first-run setup prints the created counts; running it again prints the "already contains data" refusal; running it before any account exists prints the "create the first staff account" refusal | Not run |
| After seeding, every page (customers, technicians, inventory, repairs, dashboard, reports) shows Arabic data, right-to-left, with the six repair states, one low-stock part and one outstanding invoice | Not run |
| Dashboard figures after seeding: 5 active repairs (everything except Delivered and Cancelled), revenue equals the sum of the two payments | Not run |
| Reports page opens with the current Tripoli month in both date pickers (also when the machine time zone differs) | Not run |
| Empty-state text on each list page with no rows and with a search that matches nothing ("لا توجد نتائج مطابقة للبحث.") | Not run |
| Database stopped while a page loads: Arabic error text, no stack trace, page recovers after the database is back and refresh/search is used | Not run |
| Double-submit guard on every save/confirm button (fast double click creates one record) | Not run |
| Full RTL pass: Arabic and mixed Arabic/Latin input, caret and selection, grid column order and scrolling, dropdowns, date pickers, right-side navigation, dialogs, resize, DPI 100/125/150% | Not run |
| Release build (`dotnet build RepairDesk.slnx -c Release`) starts, shows no `--preview`/`--spike` entry points, and `--seed-demo` still works | Not run |
