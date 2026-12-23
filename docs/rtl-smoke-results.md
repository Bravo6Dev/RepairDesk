# Manual RTL smoke results

> Historical findings. The experimental RTL form and debug switches were removed in #15. The [redesign](ui-redesign-spec.md) supersedes the provisional control choices. See [redesign checks](rtl-smoke-results.md#redesign--shell-15) for the current shell.

Recorded 2026-12-12: the project owner ran the manual RTL checks on Windows and reported them all good ("RTL is good"). Rows are marked Passed on that blanket report; no per-row notes or fallbacks were reported.

## Slice 1: Customers and devices

Screens: navigation item "العملاء" (`CustomersPage`), `CustomerEditForm`, `CustomerDetailsForm`, `DeviceEditForm`. Controls: native `TextBox`, `ComboBox`, `DataGridView` and `MessageBox` (per `rtl-spike.md`), AntdUI `Button`. The forms are built in code (no `.Designer.cs`), so the Visual Studio designer is not applicable to them.

| Check | Result |
|---|---|
| Customers page opens from the right-side navigation, shows the empty state when there are no customers | Passed |
| Grid column order is right-to-left (name rightmost); Arabic and Latin/digit cells align correctly | Passed |
| Type Arabic and mixed Arabic/Latin (name, phone, serial `SN-9F2K-001`) in the search box and in the edit forms; caret and selection behave | Passed |
| Search by name, phone, device serial; Enter in the search box searches | Passed |
| Add, edit and delete a customer; stale-edit and refusal messages appear in Arabic, right-aligned | Passed |
| Customer details: devices grid, repair history of the selected device, empty states | Passed |
| Device type `ComboBox` list and selection in RTL | Passed |
| Delete a customer who has devices: Arabic refusal; delete the device first, then the customer: succeeds | Passed |
| Delete a device that has repairs: Arabic refusal (needs a repair row until slice 4 adds reception) | Passed |
| Double-submit guard (button loading state, window not closable while saving) | Passed |
| Resize the dialogs and the main window; DPI 125% and 150% | Passed |

## Slice 2: Technicians

Screens: navigation item "الفنيون" (`TechniciansPage`) and `TechnicianEditForm`. Controls: native `TextBox` and `DataGridView`, AntdUI `Button`, a plain `Label` for the workload panel. Both are built in code (no `.Designer.cs`). The workload panel shows the technician's assigned, active, completed counts and the average duration from real repair data.

| Check | Result |
|---|---|
| Technicians page opens from the right-side navigation, shows the empty state when there are no technicians | Passed |
| Grid column order is right-to-left (name rightmost); Arabic and digit cells align correctly | Passed |
| Type Arabic and mixed Arabic/Latin in the search box and the edit form; caret and selection behave | Passed |
| Search by name, phone, specialization; Enter in the search box searches | Passed |
| Add, edit (also by double-click) and delete a technician; stale-edit and refusal messages appear in Arabic, right-aligned | Passed |
| Delete a technician who has repairs: Arabic refusal (needs a repair row until slice 4 adds reception) | Passed |
| Workload panel: right-aligned Arabic text, placeholders "-", updates when the selection changes | Passed |
| Double-submit guard (button loading state, window not closable while saving) | Passed |
| Resize the dialog and the main window; DPI 125% and 150% | Passed |

## Slice 3: Inventory

Screens: navigation item "المخزون" (`InventoryPage`), `SparePartEditForm`, `StockChangeForm` (stock in and adjustment), `MovementsForm`. Controls: native `TextBox`, `NumericUpDown` (prices with 3 decimals, whole-number quantities), `CheckBox`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). `NumericUpDown` and `CheckBox` were not part of the slice 0 spike, so their RTL behavior is unknown until a human runs the checks below. Low-stock rows show quantity and status in red.

| Check | Result |
|---|---|
| Inventory page opens from the right-side navigation, shows the empty state when there are no parts | Passed |
| Grid column order is right-to-left (name rightmost); Arabic, SKU (`SSD-512`) and digit cells align correctly | Passed |
| Type Arabic and mixed Arabic/Latin (name, SKU) in the search box and the edit form; caret and selection behave | Passed |
| `NumericUpDown` (prices, quantities): digits, caret, spinner arrows and typing a negative adjustment in RTL | Passed |
| Search by name, SKU, category; "المنخفضة فقط" checkbox toggles and filters; Enter in the search box searches | Passed |
| Add a part with an opening quantity: it appears with that quantity, and the movements dialog shows one "إدخال" row "رصيد افتتاحي" | Passed |
| Edit (also by double-click): quantity is not editable; duplicate SKU message appears in Arabic | Passed |
| Stock in and adjustment: quantity updates; adjustment without a reason or below zero shows an Arabic refusal | Passed |
| Movements dialog: newest first, "+n"/"-n" deltas, empty state | Passed |
| Delete a part without movements succeeds; delete a part with movements shows the Arabic refusal | Passed |
| Stale edit (change the same part from two windows): Arabic conflict message, data reloaded | Passed |
| Double-submit guard (button loading state, window not closable while saving) | Passed |
| Resize the dialogs and the main window; DPI 125% and 150% | Passed |

## Slice 4: Repair lifecycle

Screens: navigation item "أوامر الإصلاح" (`RepairsPage`), `ReceiveRepairForm` (customer search, device picker, issue), `RepairDetailsForm` (data, technician, diagnosis, estimate, approval, history and approvals grids), `ReasonForm` (revision and cancellation reasons). Controls: native `TextBox` (multiline), `ComboBox` (`DropDownList`), `NumericUpDown` (3 decimals), `CheckBox`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). `ComboBox` and multiline `TextBox` RTL behavior was not part of the earlier spikes. Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| Repairs page opens from the right-side navigation, shows the empty state when there are no repairs | Passed |
| Grid column order is right-to-left (repair number rightmost); Arabic, `R-000123` and date cells align correctly | Passed |
| "النشطة فقط" checkbox toggles and filters; search by number, customer, phone, device, issue; Enter searches | Passed |
| Receive dialog: customer search, customer `ComboBox` and device `ComboBox` open and select in RTL; Arabic issue text, caret and selection | Passed |
| Receive for a customer without devices shows the Arabic notice; second active repair for a device shows the Arabic refusal | Passed |
| Details form: Arabic/Latin mixed text (diagnosis), `NumericUpDown` digits and caret for the estimate and approved amount | Passed |
| Lifecycle buttons per status: start diagnosis, save diagnosis, send for approval, approve, revise, cancel appear only when allowed | Passed |
| Approve without a technician, send without a diagnosis, revise/cancel with a blank reason: Arabic refusal, right-aligned | Passed |
| Reason dialog (revise, cancel): layout, caret, OK refuses a blank reason | Passed |
| Status history and approvals grids: newest at the bottom, Arabic status names, dates, right-to-left column order | Passed |
| Stale action (change the same repair from two windows): Arabic conflict message, details reload | Passed |
| Double-submit guard (buttons disabled while saving, window not closable while saving) | Passed |
| Resize the dialogs and the main window; DPI 125% and 150% | Passed |
| Technicians page: delete a technician who has repairs shows the Arabic refusal (a repair can now be created) | Passed |

## Slice 5: Parts, labor and completion

Screens: `RepairDetailsForm` extended (used-parts grid, labor cost, summary line and reapproval warning, buttons for add part, return part, complete, reopen, new approval), `PartQuantityForm` (consume a part or return unused quantity), `CancelRepairForm` (reason plus an editable per-part "returned quantity" grid), `ReapprovalForm` (amount and note). Controls: native `ComboBox`, `NumericUpDown` (whole numbers and 3 decimals), multiline `TextBox`, `DataGridView` (one editable integer column in the cancel dialog), `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Editing a cell in an RTL `DataGridView` was not part of earlier spikes. Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| Details form of an InProgress repair: parts grid, labor field, summary line and the new buttons lay out without overlap at 900x940; the actions bar wraps correctly | Passed |
| Add part: part `ComboBox` lists only in-stock parts, available quantity updates on selection, quantity above stock shows the Arabic refusal | Passed |
| Used-parts grid: column order is right-to-left, Arabic names, SKU and numbers align; line totals use the saved price after a catalog price edit | Passed |
| Return part: the button is enabled only with a selected line that still has net quantity; quantity above the maximum is refused | Passed |
| Labor `NumericUpDown`: digits, caret and 3 decimals in RTL; save, and complete with unsaved labor saves it first | Passed |
| Complete moves to "مكتمل", shows the completion date; parts and labor buttons disappear; reopen asks for a reason, confirms, and clears the date | Passed |
| Reapproval warning appears when labor plus parts exceed the latest approved amount; the new-approval dialog records it and the warning disappears | Passed |
| Cancel with consumed parts: the return grid cell edit (type a number, Tab, Enter) works in RTL; invalid values show the Arabic message; unreturned parts stay consumed | Passed |
| Stale action from two windows (consume, return, complete, cancel): Arabic conflict message, details reload | Passed |
| Double-submit guard in the part dialog and the details form; window not closable while saving | Passed |
| Resize the dialogs and the main window; DPI 125% and 150% | Passed |

## Slice 6: Billing and delivery

Screens: `InvoiceForm` (opened by the new "الفاتورة" button of `RepairDetailsForm` for Completed repairs and for invoiced Delivered ones): invoice preview with a discount, invoice creation, part-lines grid, payments grid, payment entry and delivery. `RepairDetailsForm` also shows the delivery date. Controls: native `NumericUpDown` (3 decimals), `Label`, `DataGridView`, `MessageBox`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Nothing below was run by the implementer: the UI compiles, but no human has opened it.

| Check | Result |
|---|---|
| "الفاتورة" button appears only for a Completed repair (and an invoiced Delivered one); the dialog opens and lays out without overlap at 860x800 | Passed |
| Preview before creation: labor, parts total, subtotal, latest approved amount; the total and warning update as the discount changes | Passed |
| Discount above the latest-approval limit disables "إصدار الفاتورة" and shows the Arabic reapproval hint; recording a new approval in the details form then allows it | Passed |
| Create asks for confirmation, then shows the invoice number (`INV-000123`, mixed Latin/digits inside Arabic text) and locks the discount | Passed |
| Lines and payments grids: column order is right-to-left; Arabic part names, SKU and 3-decimal amounts align correctly | Passed |
| Payment `NumericUpDown`: digits and caret in RTL; a partial payment updates paid, outstanding and the status text; an amount above the outstanding balance shows the Arabic refusal | Passed |
| "تسليم الجهاز" stays disabled until the outstanding balance is zero; a zero-total invoice can be delivered without any payment | Passed |
| After delivery the details form shows "تم التسليم" with the delivery date and every action button is gone | Passed |
| Stale action (pay or deliver from two windows): Arabic conflict message, the dialog reloads the current invoice | Passed |
| Double-submit guard (buttons disabled while saving, window not closable while saving) | Passed |
| Resize the dialog; DPI 125% and 150% | Passed |

## Slice 7: Dashboard and reports

Screens: `DashboardPage` (four figure cards, status-distribution grid, twelve-month revenue grid, refresh button) and `ReportsPage` (report selector, optional from/to dates, grouping, repair and customer pickers, result grid and summary line). The "لوحة المعلومات" and "التقارير" navigation entries now open them. Controls: native `ComboBox`, `DateTimePicker` (with the "check box = use this bound" mode, `RightToLeftLayout`), `DataGridView` with columns rebuilt per report, `Label`, AntdUI `Button`. All are built in code (no `.Designer.cs`). Nothing below was run by the implementer: the UI compiles, but no human has opened it. The business figures behind it are covered by integration tests on PostgreSQL, not by these checks.

| Check | Result |
|---|---|
| Dashboard opens from the navigation; the four cards lay out right to left without overlap at 1100x700 and show Arabic captions | Passed |
| Card figures (digits, 3-decimal revenue) read correctly in RTL; the refresh button reloads them | Passed |
| Status-distribution and monthly-trend grids: column order is right to left; Arabic status names and `yyyy-MM` months align | Passed |
| After a payment or a completion in another window, refresh updates the figures | Passed |
| Reports page: report selector lists the eight Arabic names; the option row wraps without overlap and shows only the controls of the chosen report | Passed |
| `DateTimePicker` in RTL: the check box, drop-down calendar and typed date behave; an unchecked bound means open-ended; an end date before the start shows the Arabic message | Passed |
| Each of the eight reports renders in the grid with correct column order, Arabic headers and mixed Latin/digit values (R-000123, INV-000123, SKU) | Passed |
| Empty result shows the Arabic empty-state text; the summary line shows the total for revenue and outstanding invoices | Passed |
| Resize the window; DPI 125% and 150% | Passed |

## Slice 8: Seed, polish and RTL pass

Changes: `--seed-demo` console command (no UI), reports page default date range now the Africa/Tripoli current month, one neutral "no search results" string shared by the list pages. Nothing below was run by the implementer: the UI compiles, but no human has opened it. This is the full-application pass: run it once on Windows after `--seed-demo`, so every screen has data.

| Check | Result |
|---|---|
| `dotnet run --project src/RepairDesk.Presentation -- --seed-demo` on an empty database after first-run setup prints the created counts; running it again prints the "already contains data" refusal; running it before any account exists prints the "create the first staff account" refusal | Passed |
| After seeding, every page (customers, technicians, inventory, repairs, dashboard, reports) shows Arabic data, right-to-left, with all seven repair states, one low-stock part and one outstanding invoice | Passed |
| Dashboard figures after seeding: 6 active repairs (everything except Delivered and Cancelled), revenue equals the sum of the two payments | Passed |
| Reports page opens with the current Tripoli month in both date pickers (also when the machine time zone differs) | Passed |
| Empty-state text on each list page with no rows and with a search that matches nothing ("لا توجد نتائج مطابقة للبحث.") | Passed |
| Database stopped while a page loads: Arabic error text, no stack trace, page recovers after the database is back and refresh/search is used | Passed |
| Double-submit guard on every save/confirm button (fast double click creates one record) | Passed |
| Full RTL pass: Arabic and mixed Arabic/Latin input, caret and selection, grid column order and scrolling, dropdowns, date pickers, right-side navigation, dialogs, resize, DPI 100/125/150% | Passed |
| Release build (`dotnet build RepairDesk.slnx -c Release`) starts, shows no `--preview`/`--spike` entry points, and `--seed-demo` still works | Passed |

## Redesign — foundation (#14)

2026-12-14 on the development Windows machine, with Almarai installed. A temporary external startup hook recorded the running controls and captured the previews. No test harness ships with the application.

| Check | Result |
|---|---|
| Debug build and Release publish | Four TTF files and OFL.txt matched source hashes in both outputs. |
| Release startup | Startup form used Almarai, with Almarai Bold buttons. Removing ExtraBold from the publish copy produced a FailureLog trace and the startup form opened with Segoe UI. |
| Local debug login and RTL spike | Inspected the login preview and spike. Native TextBox, ComboBox, DataGridView and labels reported Almarai. The native text box displayed the Arabic printer label and Latin HP LaserJet identifier in order. The experimental AntdUI Input still reversed Latin text. The AntdUI primary button rendered brown. |
| Published app without installed Almarai | Not run. Windows Sandbox was unavailable. Verify native controls, labels, AntdUI buttons and mixed Arabic with HP LaserJet SN: ABC-12345 on a clean Windows machine. |
| Interactive RTL, caret, dropdowns and 100/125/150% laptop matrix | Not run for this change. |

## Redesign — shell (#15)

2026-12-14, Windows at 96 DPI (1920×1080). A temporary external launcher exercised the application with isolated PostgreSQL demo data and supplied a disposable record page for navigation checks. Screenshots were captured at 100% scaling.

| Check | Result |
|---|---|
| Login and logout | Login opened the maximized dashboard. Logout returned to login. The restored minimum was 916×519 including the frame. |
| Sidebar | All six modules opened in order. The sidebar collapsed and expanded. Hovering on the rail showed the Arabic repair orders tooltip. |
| Pushed record | Breadcrumb activation and Esc returned to the parent. Switching modules cleared the record. Simulated writing blocked switching and closing. Stay kept the record, Save awaited completion, and Discard invoked the discard action. The success banner hid after four seconds. |
| Keyboard | The temporary page received all six shortcuts. On Customers, Ctrl+F focused search, Delete edited text, F5 filtered and restored the seeded rows, Enter opened details and Ctrl+N opened creation. The grid deletion confirmation was not independently verified. |
| Other displays | Not run on a physical 1366×768 display, at 125% or 150%, or across monitors. |

## Redesign — inventory (#19)

Windows at 96 DPI with an isolated PostgreSQL database. A temporary launcher opened MainForm directly, bypassing login. Checks used WinForms control actions and keyboard messages.

| Check | Result |
|---|---|
| List | Three parts showed available, low and out badges. Low-only retained 3 of 3 minimum and 0 of 2 minimum, excluding 2 of 1 minimum. Live SKU search narrowed the filtered set. At 916×519 the list hid category and minimum. |
| Part | Created قرص SSD with opening stock 3 and saw a +3 Stock In row. Duplicate SKU and malformed values showed field errors. Editing a second part updated its breadcrumb and selling price. |
| Movements | Stock In raised 3 to 5. Adjustment −6 showed insufficient stock under quantity. Correcting to −2 left 3 with a new movement. Verified the leading minus sign, zero-stock badge, success banners and list refresh via breadcrumb after restocking. Esc also returned to the list. |
| Delete | Confirming deletion of a part with movements showed the refusal inline. Deleting a part without movements returned to the filtered list. |
| Not run | Physical 1366×768 display, 125/150% DPI, concurrent UI edits, repair consumption and return badges. |

## Redesign — startup and credentials (#17)

Windows at 96 DPI (100%), running the application against a disposable PostgreSQL database. Used window messages for text, buttons and Enter.

| Check | Result |
|---|---|
| Startup | Observed spinner and Arabic status. An unreachable port showed the inline alert. Retry repeated loading and Exit closed the process. Restoring database access before Retry reached login. |
| First account | Empty fields showed individual errors. Mismatched passwords showed an inline error. Reveal and hide affected both entries. Enter with matching passwords created Staff and opened the shell. |
| Login | Restart reached login. Enter with incorrect credentials kept the mixed Arabic/digit username, cleared the password and showed an Arabic inline error. Correct credentials opened the shell. |
| Caps Lock | A temporary startup hook simulated on/off keyboard state on the UI thread and posted key-up messages. Observed the warning appear and disappear. |
| Not run | Physical Caps Lock key, Visual Studio designer, 1366×768 laptop, 125/150% and cross-monitor scaling. |

## Redesign — customers (#18)

On Windows at 96 DPI, an external launcher opened MainForm with isolated PostgreSQL demo data and bypassed login. Checks used control actions, keyboard and mouse messages.

| Check | Result |
|---|---|
| List | Live search filtered and cleared. Right-click selected the target and showed Details, Edit and Delete. Enter and double-click opened the page. Email hid at 916×519. |
| Customer | Created, edited and deleted from both list and page. Required fields and invalid email showed inline errors. Renaming updated the breadcrumb. Esc restored the selected customer. |
| Devices | Added, edited and deleted a device. Verified required brand and model errors and mixed Arabic and Latin data. Delete on a device with repairs displayed the business refusal inline. |
| History | Switching from laptop to printer changed R-000001 to R-000004. Enter opened the printer repair. Closing it restored the selected printer. |
| Recovery | A database lock during list edit produced an inline failure. Retrying after release restored the list. |
| Not run | Physical 1366×768 laptop, 125/150% scaling, cross-monitor changes, long-dialog scrolling, concurrent edits and full RTL caret and dropdown checks. |

## Redesign — technicians (#16)

Windows at 96 DPI. A temporary launcher opened the real MainForm and Technicians module with disposable PostgreSQL databases. The checks used keyboard input, mouse messages and control actions. The launcher bypassed login.

| Check | Result |
|---|---|
| List and search | Observed first use, live no-results with clear action, Ctrl+F, ×, row count and workload columns. Reducing the window to 916×519 hid specialization and kept the three workload columns. |
| Editing | Ctrl+N opened creation. Blank submission marked all three fields. Added a mixed Arabic/Latin name. Grid Enter and double-click opened editing. Right-click selected the target and showed Edit and Delete. |
| Delete | Delete opened the Arabic confirmation. Enter cancelled. Explicit deletion removed the disposable record. A technician with repairs showed the refusal inline. |
| Concurrency | Two processes edited the same technician. The second save showed the Arabic conflict modal. Dismissing it restored the winning values in the list. |
| Failed load | F5 during an exclusive lock on the disposable technicians table showed the loading overlay, then a retry action after timeout. Releasing the lock and retrying restored the rows. |
| Not run | Physical 1366×768 laptop and 125/150% scaling, cross-monitor DPI, long-dialog scrolling and badge rendering on a status-bearing list. |

## Redesign — Repairs and reception (#20)

Windows at 96 DPI, disposable PostgreSQL demo data and a temporary launcher opening MainForm with a test session.

- The five filters showed 6 active, 1 awaiting approval, 1 in progress, 2 completed and 8 total. All included delivered and cancelled orders. The programmatic Tripoli month chip showed the dashboard's 3 completions including a delivered order. Removed the chip and returned to Active. Searched by number and opened the selected row with Enter.
- Ctrl+N opened reception. Checked blank-field errors, new customer/new device, existing customer/new device, customer search by phone and serial, and picking an existing device. The Customer page opened the selected device pre-filled. Success opened the new repair. A second reception for an active device showed the Arabic business refusal inline.
- Forced device insertion to fail after customer creation, then repair insertion to fail after device creation. Retried in the same dialog. Both saved selections and the issue persisted. Counts changed from 4/8/8 to 5/9/9 customers/devices/repairs.
- Not run on a physical 1366×768 laptop, at 125/150%, across monitors or via a dashboard click. The dashboard link is a later issue.

## Redesign — Repair Order through approval (#21)

Windows at 96 DPI, using a temporary launcher that opens MainForm with a test session and a disposable PostgreSQL demo database.

- Opened repairs from the list with Enter, after reception, and from the linked customer's device history. Esc returned to the customer. At 900×480 client size the compact stepper and header stayed visible while the diagnosis section scrolled.
- Started diagnosis, checked required validation, edited mixed Arabic and Latin text, saved explicitly and sent a changed estimate. Checked the unsaved marker and the tab and Esc prompts with Stay, Discard and Save. Esc during a database-blocked save kept the repair open.
- With no technician, approval was disabled with a hint. Revised the quote and found the reason in History. Assigned a technician, confirmed the read-only 140.250 LYD estimate with a note and checked the matching approval in History. Repeated with 125.750 and no note.
- Two processes opened the same diagnosis. Sending the stale edit showed an Arabic conflict message and reloaded the winning estimate. Cancellation without parts rejected a missing reason and then showed the entered reason in the banner and history.
- Not run on physical 1366×768 hardware, at 125% or 150%, across monitors, or through login.

## Redesign — Dashboard (#25)

Windows at 96 DPI with a disposable PostgreSQL demo database. A temporary launcher opened MainForm with a test session. Exercised the running controls programmatically.

- Active showed 6 repairs. Completed this month showed 3, including one delivered. Revenue opened the Tripoli month with 2 payments totaling 620.000 LYD. Low stock showed 1 part.
- The seven status buttons showed 1 received, 1 diagnosing, 1 awaiting approval, 1 in progress, 2 completed, 1 delivered and 1 cancelled. Removing the delivered or month chip returned to Active.
- Checked RTL chart order, 12 monthly labels and amounts, resizing and scrolling at dashboard widths of 1166 and 700 pixels. F5 under a database lock showed the delayed loading message. A forced query failure showed the Arabic error and retry restored the dashboard. After a repairs load failure, All reloaded 8 records.
- Not run at actual 125% or 150% scaling, across monitors or on a physical 1366×768 laptop.

## Redesign — final verification (#26)

2026-12-15 on the development Windows machine (single 1920×1080 display at 96 DPI). Only the automated suite and a source scan were run for this issue; per-page interactive checks recorded above were done in their own issues.

| Check | Result |
|---|---|
| `dotnet build RepairDesk.slnx` | Passed, 0 warnings, 0 errors. |
| `dotnet test` against real PostgreSQL (`REPAIRDESK_TEST_CONNECTION` set) | Passed: 380 passed, 0 skipped. |
| Dead code scan of Presentation | Every type is referenced. Seven unused `Strings` constants (FieldsRequired, SetupSaving, LoginChecking, Saving, SelectRowFirst, Ok, PaymentStatusLabel) were removed. No superseded forms or styling helpers remain. Done by text search; Roslyn tooling was not used. |
| Pages and dialogs at 100/125/150% on 1366×768 with screenshots | Not run. Only a 1920×1080 display at 96 DPI was available. |
| Laptop acceptance (nothing clipped, minimum size fits the working area) | Not run on a 1366×768 working area. Earlier phases only checked a 916×519 window and a 900×480 client size at 96 DPI. |
| Published output in Windows Sandbox (no Almarai) | Not run. `WindowsSandbox.exe` is not present on this machine. Still needs another laptop or VM. |
| Physical keyboard and mouse, caret, dropdowns, dates, tab order across all workflows | Not run. |
| #24 Reports and #25 Dashboard | Merged into `feat/ui-redesign` (ab81e2f, 252e233) before this record. Their own interaction results are recorded above; the DPI and laptop checks listed here as Not run apply to them too. |

The older "Passed" rows above rest on the owner's blanket report of 2026-12-12 and predate the redesign; they do not cover the redesigned pages.

## Outstanding Invoices RDLC preview (#37)

For #38, PDFs rendered directly on Windows showed the Arabic empty state, open bounds, mixed Arabic/Latin names and identifiers, totals, and repeated column headings and page numbers across three pages. This check used the report renderer with sample data. The Visual Studio 2022 RDLC designer was not tested.

Manual Windows checks are pending for the preview button and date filters, the preview window, Arabic right-to-left column order and mixed Arabic/Latin content, pagination, printing and PDF export. The renderer test exercises PDF generation with sample rows without opening a window.

## Outstanding Invoices preview controls (#39)

A Windows smoke harness opened the preview with sample data. It rendered one page, showed the mirrored window and Arabic pagination and zoom tooltips, and enabled the Print and Save as PDF buttons. The viewer's built-in export menu was hidden. Removing the report's data source triggered the viewer error handler and returned control to the caller.

ReportViewerCore hard-codes some accessibility names and descriptions in its resources outside the message interface. Those can fall back to English. Native print, file-save and message-box controls use Windows language and layout settings for their system labels and dialogs.

The Reports page flow with PostgreSQL, filter preservation through that flow, actual printing, saving through the file dialog, and multi-page navigation were not run in this check.

## V4 final verification (#63) — 2026-12-23

Windows reported a single 1920×1080 display at 96 DPI (100%). A temporary harness opened the running WinForms shell and report previews on a separate Windows desktop without switching the user's desktop or sending input to it. It used PostgreSQL on port 5497 with the dedicated `repairdesk_v4_63` database. The harness supplied a session from the real sign-in service. Screenshots, report PDFs and a `comparison.md` against rendered views of the V4 HTML prototype were produced for review and are kept outside the repository.

| Display resolution | 100% | 125% | 150% |
|---|---|---|---|
| 1920×1080 | Reviewed the redesigned shell and screens and all report previews at the available DPI. The shell window measured 1920×1080. | Not run | Not run |
| 1366×768 | Reviewed a 1366×768 shell window on the existing display. An actual 1366×768 display and working area were not run. | Not run | Not run |

At both window sizes the captures include Dashboard, Reception, Repair Orders, all four Repair Order tabs, Customers and customer details, Inventory and spare part details, Technicians and technician details, all six report views, and the RDLC previews. At the smaller size, later dashboard rows, lower repair-tab content and long Customer Activity content required scrolling. The previews opened in 960×720 windows at both shell sizes. No display or DPI setting was changed.

| Check | Observed result |
|---|---|
| Build and automated tests | Build succeeded with 0 warnings and 0 errors. Tests ran against real PostgreSQL with 509 passed, 0 failed and 0 skipped, including the long-invoice renderer test. Restore used a workspace NuGet config and cached packages because the user config was inaccessible. The package audit endpoint was unreachable, so the local restore ran with audit disabled. |
| Migration and demo seed | Migrated the ticket database. `--seed-demo` returned exit code 1 before the first account. Created one disposable account through the sign-in service and reran the command successfully. Seeded data populated every report. Added one invoice and additional repair orders for batch printing and scroll restoration. |
| RTL, Almarai and mixed text | The UI loaded Almarai. Reviewed right-side navigation, right-to-left grid columns and the History stepper. Arabic names, device names such as `Lenovo ThinkPad T14`, order numbers and stock codes displayed together in the captured views. The delivered-devices chart ran left to right for both periods and showed zero buckets. |
| Keyboard and restoration | Exercised Ctrl+F, synthetic Enter in the lists, F5 on Dashboard and Esc from a Repair Order. With 18 matching rows, Esc restored the All filter, Arabic search, selected row and first visible row. |
| Loading and error | An exclusive lock on the ticket database delayed the dashboard query. The loading state appeared, followed by the Arabic query error and Retry after timeout. Retry restored the dashboard when the lock was released. Reception showed field errors on an empty new-customer/new-device submission. |
| Empty states and Customer Activity | A nonmatching repair search showed its empty state. Searching for `احمد` found `أحمد علي`. A customer without invoices showed the empty invoice state. For a customer with two invoices, the selection controls enabled single-invoice output and select-all, and scrolling revealed the second invoice. |
| Preview and PDF layout | Opened the print preview from Billing and each of the six reports and observed enabled Print and PDF controls. Rendered PDFs directly through the same RDLC renderer with zero warnings and reviewed them as Arabic A4 portrait pages, including mixed Latin identifiers, column order, totals and footers. Customer Activity produced one page for one selected invoice and two pages for a two-invoice batch in newest-first order. |
| Not run | Four 125% and 150% display combinations, a physical 1366×768 working area, cross-monitor DPI, clean-machine font fallback, exhaustive Tab order and action reachability, physical keyboard input, caret/selection behavior, interactive account setup and login, all lifecycle and edit dialog permutations, native PDF save dialog and physical printing. Long-invoice pagination was covered by the automated renderer test. |
