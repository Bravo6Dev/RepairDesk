# RepairDesk — UI/UX Redesign Specification and Implementation Plan

Status: **proposed, awaiting approval**. No implementation starts before approval.

Inputs: the approved brief (D-01…D-14) and the grilling decisions in `docs/ui-redesign-decisions.md` (Q1–Q30). Where this document and the decision log differ, the decision log wins and this document is corrected.

---

## 1. Scope

In scope: the whole Presentation layer — shell, navigation, every page and dialog, the design system, bundled fonts, icons, feedback patterns, DPI/laptop behavior; removal of the RTL spike.

Business/domain changes (exactly two, both approved):

1. `RepairOrder.ApproveEstimate` stops taking an amount and records the Estimate (Q22).
2. `RepairService.ListAsync` gains an optional completed-in-period filter (Q30).

Out of scope: schema, migrations, EF configuration, concurrency handling, other business rules, dark mode, theme switching, printing/export (reporting engine still deferred), roles, animation, any new UI framework or chart library.

## 2. Problems being fixed

| # | Problem | Fixed by |
|---|---|---|
| 1 | Nested modal stack; Repair (900×940) and Invoice (860×800) dialogs do not fit 1366×768 | In-shell record pages, tabs, internal scrolling (§5, §7) |
| 2 | Repair screen: flat label/value table, 13 toggling buttons, string-concatenated summary | Header + stepper + tabs + contextual actions (§7.3) |
| 3 | Dead nav entries (Devices, Invoices); identity-less shell | New shell (§5) |
| 4 | Generic list template, button-driven search, stock grids, distant action bar | List template, live search, themed grid (§6) |
| 5 | Invoice data flat, payment buried | Billing tab (§7.4) |
| 6 | MessageBox-driven, inconsistent feedback | Inline alerts, banners, ConfirmDialog, empty/loading states (§6) |
| 7 | Scattered styling values; Designer hard-coded colors | Central `Theme` + components (§4) |
| 8 | Reports filter row wraps unpredictably | Report list + fixed filter bar (§7.9) |

## 3. Principles

- Neutral warm surfaces; brown only for identity (sidebar) and emphasis (primary action, selection, focus).
- One primary action per screen region. Destructive actions are separated and confirmed.
- RTL-first: start = right, end = left. Breadcrumbs, steppers and charts read right-to-left.
- Every action reachable at 1366×768 and 150% DPI, by mouse and keyboard.
- Native WinForms controls styled by the theme; AntdUI only for Button (and its built-in SVG icons), per `docs/rtl-spike.md`.

## 4. Design system

Location: `src/RepairDesk.Presentation/Design/`. Replaces `Infrastructure/Ui.cs` and `Infrastructure/FormBuilder.cs`.

### 4.1 Colors (`Theme.Colors`)

| Token | Hex | Use |
|---|---|---|
| Brown900…Brown100 | #3D251E … #D8CBC4 | Palette (D-02) |
| Sidebar | #3D251E | Sidebar background |
| SidebarSelected | #5B3E31 | Selected nav item; accent bar Brown 200 #BCA89F |
| Primary | #765341 | Primary buttons, links, focus |
| PrimaryHover | #5B3E31 | Primary hover/pressed |
| Selected | #D8CBC4 | Grid selection, selected list item |
| AppBackground | #F7F4F2 | Window/content background, grid header |
| Surface | #FFFFFF | Cards, dialogs, inputs |
| TextPrimary | #29201C | Body text |
| TextSecondary | #6B625E | Captions, labels, counts |
| TextDisabled | #A8A09C | Disabled |
| Border | #E4DCD7 | Card/input borders |
| Divider | #EFE9E5 | Grid row lines, separators |
| Focus | #765341 | Focus border |
| Success / tint | #15803D / #DCFCE7 | |
| Warning / tint | #B45309 / #FEF3C7 | |
| Error / tint | #B91C1C / #FEE2E2 | |
| Info / tint | #3B6E8F / #E3EEF4 | |

Status badges (tint background, strong text):

| Repair status | Style |
|---|---|
| تم الاستلام | Brown 100 / Brown 800 |
| قيد التشخيص | Info |
| بانتظار الموافقة | Warning |
| قيد الإصلاح | Brown 500 tint / Brown 800 |
| مكتمل | Success |
| تم التسليم | Surface, Border outline, TextSecondary |
| ملغى | Error tint, muted |

Payment: غير مدفوع Error · مدفوع جزئياً Warning · مدفوع Success. Stock: منخفض Warning · نفد Error · متوفر Success.

### 4.2 Typography (`Theme.Type`) — Almarai, sizes in points (scale with DPI)

| Role | Size / weight |
|---|---|
| PageTitle | 16 ExtraBold |
| SectionTitle | 12 Bold |
| Body, Input, TableCell | 10 Regular |
| Button, TableHeader, Label emphasis | 10 Bold |
| Caption | 9 Regular |
| Kpi | 22 ExtraBold |
| BrandMark | 18 ExtraBold |

No other font sizes or weights are created outside `Theme.Type`.

### 4.3 Spacing and dimensions (logical px, DPI-scaled at runtime)

Spacing scale: 4, 8, 12, 16, 24, 32, 48 (`Theme.Space.Xs…Xxxl`).

| Element | Value |
|---|---|
| Page padding | 24 (16 when content width < 800) |
| Card padding | 16 |
| Section gap | 24 |
| Field gap (between fields) | 16; label→input 4 |
| Control height (input, button) | 36; compact button 32 |
| Grid row / header | 40 / 40 |
| Sidebar | 200 expanded / 64 rail; nav item 44 |
| Page header | 56 |
| Dialog width | S 440 / M 600 |
| Border | 1; radius 6 (buttons, cards, badges) |

Dimensions are applied through `Theme.Scale(int)` using the control's `DeviceDpi`, never as raw constants in forms.

### 4.4 Fonts

- Almarai Light/Regular/Bold/ExtraBold TTF + `OFL.txt` in `src/RepairDesk.Presentation/Assets/Fonts/`, copied to output and publish (`CopyToOutputDirectory`/`CopyToPublishDirectory`).
- `Design/AppFonts.cs` at startup (before any form): for each file, `AddFontResourceEx(path, FR_PRIVATE)` (GDI, for native `TextBox`/`ComboBox`/`DataGridView`/`TextRenderer`) and `PrivateFontCollection.AddFontFile` (GDI+, for AntdUI and owner-draw). Fonts created from the collection's `FontFamily`.
- AntdUI global font and colors configured once (`AntdUI.Config` / `Style.Db` primary colors) from the theme.
- Failure: log to `FailureLog`, fall back to Segoe UI, app continues.
- Note: Almarai is installed on the development machine, so dev screenshots do not prove bundling. Portability is proven only in Windows Sandbox (§9).

### 4.5 Icons

AntdUI built-in SVG icons (verified present in 2.4.24, e.g. `DashboardOutlined`, `ToolOutlined`, `TeamOutlined`, `SearchOutlined`). Used on: nav items, page primary actions, search box, empty states, alerts. Rendered to bitmaps for owner-drawn controls at the current DPI.

### 4.6 Components (`Design/`)

| Component | Kind | Notes |
|---|---|---|
| `Theme` | static tokens | colors, type, spacing, `Scale` |
| `Buttons.Primary/Default/Danger/Text` | factory over AntdUI.Button | icon optional, tooltip with shortcut |
| `Inputs.Text/Multiline/Money/Whole/Combo/Date` | factory over native controls | border/focus styling, RTL, Almarai |
| `Field` | factory | label-above + input + error text + `*` |
| `Grids.Create` + `Grids.Column/Money/Date/Status` | factory over DataGridView | §6.3 styling, badge painting, column priority for narrow widths |
| `Card` | small class | Surface, 1px Border, radius, padding |
| `StatusBadge` | small class | painted pill; also used in grid cell painting |
| `PageHeader` | factory | breadcrumb/title, count, actions |
| `Toolbar` | factory | search/filters at start, actions at end |
| `SearchBox` | factory | icon, clear (×), 300 ms debounce, Enter = now |
| `QuickFilters` | factory | toggle buttons with counts |
| `InlineAlert` | small class | success/info/warning/error, optional action button |
| `EmptyState` | small class | icon, message, optional action (first-use / no-results / failed) |
| `LoadingOverlay` | helper | appears after 300 ms |
| `AppDialog` | base form | S/M width, content-height with cap + scroll, footer, Accept/Cancel |
| `ConfirmDialog` | AppDialog | verb buttons, danger variant, safe default |
| `Format` | static | money `1,250.500`, `… د.ل`, dates `yyyy/MM/dd` and `yyyy/MM/dd  HH:mm`, Western digits |

`Dialogs.RunAsync` keeps its contract (`ActionOutcome`, never blind retry); its error presentation moves to InlineAlert/field errors, except Stale which remains a modal message followed by reload.

## 5. Shell and navigation

- `MainForm`: opens maximized. Sidebar (start/right) + content host.
- Sidebar: brand mark at top; nav items with icon + label — لوحة المعلومات، أوامر الإصلاح، العملاء، المخزون، الفنيون، التقارير; collapse toggle (200 ↔ 64, labels become tooltips); user name + quiet "تسجيل الخروج" at bottom. Owner-drawn native control.
- Content host with a **navigation stack**: module pages are roots; record pages (Repair, Customer, Spare Part) push onto the stack. Breadcrumb in the page header navigates back; Esc = back. Switching module clears the stack.
- Leaving a page asks the page first: refused while a write is in flight; unsaved edits → ConfirmDialog (حفظ / تجاهل / البقاء).
- Success banner slot at the top of the content host (auto-hide 4 s).
- Keyboard routing: Ctrl+F, Ctrl+N, Enter, Delete, Esc, F5 dispatched to the active page.
- MinimumSize computed at runtime from the current screen's working area, DPI and window frame (never larger than what fits); recomputed on `DpiChanged` / monitor change.
- Removed: `ComingSoonPage`, Devices and Invoices entries, debug spike button.

## 6. Shared patterns

### 6.1 List page template

Page header (title + muted count at start, one primary create action at end) → toolbar (SearchBox and filters at start; selection-dependent actions at end; Delete as a separate danger text button) → grid in a Card filling the rest. Double-click/Enter opens; right-click `ContextMenuStrip` mirrors the toolbar actions. Actions disabled until a row is selected.

### 6.2 Search and filters

Live search, 300 ms debounce, Enter immediate, clear (×). Filters apply on change. The existing load-sequence guard is kept.

### 6.3 Tables

Flat header (AppBackground, 10 Bold), 40 px rows, no vertical lines, Divider row lines, Selected background kept when unfocused, status columns painted as badges, numeric columns end-aligned, money column headers carry `(د.ل)`. Lists show dates without time; history/detail grids show time. Columns have a priority; lower-priority columns hide when the grid is narrow.

### 6.4 Create/edit dialogs

`AppDialog`; labels above inputs; two field columns for wide forms (customer, spare part); S 440 / M 600; height to content, capped to the working area with scroll; footer with top border, buttons grouped at the end, primary first in reading order (`[حفظ] [إلغاء]`); `*` on required fields; Accept/Cancel buttons wired.

### 6.5 Validation

Client-side required/format checks shown under the field (error border + text) before calling the service. Field-mapped business codes: `SkuAlreadyExists` → SKU, `DiscountExceedsSubtotal` → discount, `PaymentExceedsOutstanding` → payment amount, `InsufficientStock` → quantity. Other business errors → InlineAlert at the top of the dialog/section. `ConcurrencyConflict` / `NotFound` → modal message, then reload.

### 6.6 Feedback

- Success banner only for non-obvious outcomes: payment recorded, device delivered, stock received/adjusted, repair cancelled, invoice created.
- ConfirmDialog for: delete, cancel repair, reopen, create invoice, deliver, approve, discard unsaved changes.
- Errors inline where they happened; failed loads show EmptyState(failed) with "إعادة المحاولة".

### 6.7 Loading and empty states

Overlay "جارٍ التحميل…" after 300 ms; button spinners (`Loading`) during actions; inputs disabled while busy. EmptyState variants: first-use (with create action), no-results «لا نتائج مطابقة لـ «…»» (with "مسح البحث"), failed (with retry).

### 6.8 Keyboard

Ctrl+F search · Ctrl+N primary create · Enter open · Delete delete (confirmed) · Esc close/back · F5 refresh. Shown in tooltips.

## 7. Screens

### 7.1 Authentication (Startup, First-run setup, Login)

Shared layout: AppBackground window, centered Card with brand mark (icon, "RepairDesk" ExtraBold, «إدارة مركز الصيانة»), title, label-above fields, full-width primary button, InlineAlert for errors. Password: native TextBox with show/hide toggle and Caps Lock warning. Enter submits. Startup: loading (spinner, «جارٍ الاتصال بقاعدة البيانات…») and error (retry / exit) states in the same card. Standard fixed dialog border.

### 7.2 Repairs list

Template §6.1. Primary: "استلام جهاز" (Ctrl+N). Quick filters with counts: النشطة (default) · بانتظار الموافقة · قيد الإصلاح · المكتملة · الكل. "الكل" queries `activeOnly: false`; the others filter the active list client-side. Removable chip «أُكملت هذا الشهر» when opened from the dashboard KPI (Q30 query). Columns (priority): number, status badge, customer, device, received date, technician*, reported issue* (*hidden when narrow). Row opens the repair page.

### 7.3 Repair page

**Header (pinned):** breadcrumb `أوامر الإصلاح › R-000123`, status badge, customer (link to customer page), device, technician + "تغيير" (small dialog), action area. **Stepper** full width: استلام › تشخيص › موافقة › إصلاح › مكتمل › تسليم; compact single line below 560 px content height; cancelled → error banner with reason instead.

**Tabs** (styled AntdUI text buttons switching panels; opens on the tab matching the status):

| Tab | Content |
|---|---|
| التشخيص | Reported issue (read-only), diagnosis, estimate; "حفظ التشخيص" while Diagnosing |
| القطع والتكلفة | Parts grid (consumed/returned/net, price, line total), "إضافة قطعة", "إرجاع قطعة"; labor cost + "حفظ"; summary: تكلفة القطع / أجور العمل / الإجمالي قبل الخصم / آخر مبلغ موافق عليه |
| الفاتورة والدفع | §7.4 (visible from Completed) |
| السجل | Status history grid, approvals grid |

Unsaved-edit marker per section; tab switch and page leave guarded (Q17).

**Actions by status:**

| Status | Primary (header) | Secondary | Danger |
|---|---|---|---|
| Received | بدء التشخيص | — | إلغاء الإصلاح |
| Diagnosing | إرسال للموافقة (saves diagnosis first) | — | إلغاء الإصلاح |
| AwaitingApproval | تسجيل الموافقة (disabled with hint «عيّن فنياً أولاً» when no technician) | تعديل التقدير (reason) | إلغاء الإصلاح |
| InProgress | إكمال الإصلاح (saves labor first) | — | إلغاء الإصلاح (with returns dialog when parts are consumed) |
| Completed, no invoice | إنشاء الفاتورة (opens billing tab) | إعادة فتح (confirm + reason) | — |
| Completed, invoice, balance > 0 | تسجيل دفعة | — | — |
| Completed, paid | تسليم الجهاز | — | — |
| Delivered / Cancelled | — | — | — |

**Approval:** ConfirmDialog showing the Estimate read-only + optional note; calls the amount-less domain method (§8.1). No approval inputs on the page.

### 7.4 Billing tab

- **Before invoice:** read-only preview (labor, part lines, الإجمالي قبل الخصم), discount input, large إجمالي الفاتورة. If `subtotal − discount > latest approved`: warning InlineAlert with "تسجيل موافقة جديدة" and "إنشاء الفاتورة" disabled. Reapproval dialog: total after the entered discount read-only + optional note. "إنشاء الفاتورة" confirmed (final, immutable).
- **After invoice:** summary Card (invoice number, payment badge, إجمالي / المدفوع / المتبقي — المتبقي largest and status-colored); invoice lines grid; payments grid. "تسجيل دفعة" dialog defaults to the outstanding balance. "تسليم الجهاز" primary at zero balance, otherwise disabled with «يجب سداد المتبقي قبل التسليم»; confirmed.
- No print button.

### 7.5 Reception dialog (M)

Sections: العميل (search existing or "عميل جديد" inline fields) → الجهاز (pick the customer's device or "جهاز جديد" inline fields) → العطل المبلغ عنه. Save runs `CustomerService.CreateAsync` → `DeviceService.AddAsync` → `RepairService.ReceiveAsync` as needed. After any step succeeds, the dialog switches to the saved record (existing customer/device selected), so a retry after a later failure never duplicates. Opened pre-filled from the customer page's "استلام للإصلاح". On success, opens the new repair page.

### 7.6 Customers

List: template; columns name, phone, email*, device count. Customer page: header Card (name, phone, email, address; تعديل / حذف), devices grid (add / edit / delete / استلام للإصلاح), selected device's repair history grid (rows open the repair page). Customer and device dialogs per §6.4.

### 7.7 Inventory

List: template; filter "منخفض المخزون فقط"; columns name, SKU, category*, selling price, quantity, min*, stock badge; purchase price on the part page. Part page `المخزون › {name}`: summary Card (stock, min, purchase/selling price, badge), actions إدخال مخزون / تسوية / تعديل / حذف, movements grid with type badge. Stock change and part dialogs per §6.4.

### 7.8 Technicians

List: template; columns name, phone, specialization*, active, completed, average duration. Dialog M.

### 7.9 Dashboard

Header with refresh (F5). Four clickable KPI Cards: active repairs → Repairs (النشطة); completed this month → Repairs with «أُكملت هذا الشهر»; revenue this month → Revenue report for the current Tripoli month; low stock → Inventory low-only. Caption «الإيرادات المحصلة فعلياً» under revenue. Status distribution: GDI+ horizontal bars in badge colors, rows clickable to the matching status filter. 12-month revenue: GDI+ vertical bars with month labels and values. Each drill-down shows the same dataset as its figure.

### 7.10 Reports

Report list at the page start, grouped: مالية (الإيرادات، الفواتير غير المسددة، فاتورة إصلاح) · تشغيلية (حسب الحالة، أداء الفنيين، سجل العميل) · المخزون (الأكثر استخداماً، منخفض المخزون). Fixed per-report filter bar (`TableLayoutPanel`), "عرض التقرير", results grid, summary footer Card. No printing/export text in the UI.

### 7.11 Small dialogs

Reason (S), part quantity (S, searchable in-stock part list), cancel-with-returns (M), technician change (S), payment (S), approval/reapproval (ConfirmDialog), stock change (S/M). All `AppDialog`.

### 7.12 Account settings

Open الإعدادات from a dedicated sidebar button with a gear icon and Arabic label. The staff name remains separate. The page has two cards for the signed-in staff member.

- المعلومات الشخصية shows the display name, sign-in phone and read-only creation date. Save name, phone and photo changes together. Require the current password when changing the phone.
- Display a circular photo with initials as the fallback. Allow upload, replacement and removal. Accept JPEG and PNG files up to 5 MB. Automatically crop to a square and resize before storing the processed image in PostgreSQL.
- الأمان opens a separate تغيير كلمة المرور dialog with current password, new password and confirmation. Save independently of pending profile edits.

## 8. Business/domain changes

### 8.1 Approval equals Estimate (Q22)

`RepairOrder.ApproveEstimate(string? note, int staffAccountId, DateTime atUtc)` records an Approval for `EstimatedCost`; `RepairService.ApproveAsync` drops its amount parameter. Call sites updated in `RepairService`, `DemoSeeder` and tests (`tests/RepairDesk.Tests/Unit/RepairOrderTests.cs`, `RepairOrderPartsTests.cs`, `InvoiceTests.cs`, and the integration tests that approve). Any test that approved an amount different from the estimate is rewritten to set that amount as the estimate, preserving what it verifies. New unit test: the recorded approval equals the estimate. Separate commit, before UI work.

### 8.2 Completed-in-period list filter (Q30)

`RepairService.ListAsync` gains an optional `(DateTime StartUtc, DateTime EndUtc)? completedWithin`, filtering `CompletedAt >= start && CompletedAt < end` regardless of current status; the UI passes `ReportingCalendar.MonthRange(now)`. Integration test (real PostgreSQL): list count equals `DashboardSnapshot.CompletedThisMonth`, including a delivered repair completed this month and excluding one completed last month. Separate commit.

## 9. Verification

- `dotnet build RepairDesk.slnx` and `dotnet test` green after every phase.
- Per phase: run the app, exercise the phase's workflows by hand (real interaction, not only screenshots), capture screenshots at 100%.
- Final matrix: every page and dialog at 100%, 125%, 150% on a 1366×768 display — screenshots plus interaction (keyboard shortcuts, tab order, scrolling, resizing, sidebar collapse, Arabic and mixed input, caret, dropdowns, dates).
- Font portability: `dotnet publish` output run in Windows Sandbox (no Almarai installed); verify Almarai in native controls, AntdUI buttons, owner-drawn nav/badges/charts and mixed `HP LaserJet SN: ABC-12345`. Fallback environment: another laptop or VM.
- Acceptance criteria (Q28): nothing clipped; header and primary actions never scroll away; every action reachable by mouse and keyboard; MinimumSize fits the working area.
- Records: new redesign section in `docs/rtl-smoke-results.md`; fix the "Not run" inconsistencies in `README.md` and `docs/acceptance-walkthrough.md`. Only checks actually performed are recorded; anything not run is marked "Not run".

## 10. Implementation plan

Each phase is a vertical slice that builds, passes tests and is exercised in the running app before the next starts. Commits only when requested.

| Phase | Deliverable | Verification |
|---|---|---|
| 0 | Domain/Business: §8.1, §8.2 with tests | `dotnet test` |
| 1 | Foundation: fonts + license + loader, `Theme`, AntdUI global style, `Format`, components (§4.6), `AppDialog`, `ConfirmDialog` | A temporary local harness is **not** added to the app; components verified through phase 2/3 screens. **Font spike first**: publish + Windows Sandbox check of a minimal themed window before building on it |
| 2 | Shell: sidebar with icons/collapse, navigation stack, breadcrumb, leave guards, banner slot, keyboard routing, runtime MinimumSize, maximized start. Spike removal (§11) | Navigate all modules; collapse; Esc/back; DPI change |
| 3 | Startup, first-run setup, login | Fresh database run; wrong password; DB down → retry |
| 4 | Technicians, Customers list, Inventory list + their edit dialogs (validation, field-mapped errors, empty/loading states, live search, context menus) | CRUD each; duplicate SKU; delete refused; concurrency conflict (two instances) |
| 5 | Customer page, Spare Part page (movements, stock in, adjust) | Device add/edit/delete; stock flows; back navigation |
| 6 | Repairs list (quick filters, completed chip) + reception dialog | New/new, existing/new, existing/existing; forced failure after customer created → retry without duplicate |
| 7 | Repair page: header, stepper, tabs, diagnosis, parts/labor, history, lifecycle actions, approval, revise/reopen/cancel dialogs, unsaved guards | Full lifecycle Received → Completed; revise; cancel with returns; reopen; conflict from second instance |
| 8 | Billing tab: preview, reapproval, invoice creation, payments, delivery | Discount within/over approval; partial + full payment; delivery gating |
| 9 | Dashboard: KPI cards with drill-downs, GDI+ status bars and revenue chart | Each drill-down count equals its KPI |
| 10 | Reports page | All eight reports with filters |
| 11 | Final verification matrix (§9), docs updates | Recorded results |

Old `Ui`, `FormBuilder`, superseded forms (`RepairDetailsForm`, `InvoiceForm`, `CustomerDetailsForm`, `MovementsForm`, `ReapprovalForm`) are deleted in the phase that replaces them, never left as dead code.

## 11. RTL spike removal (D-09)

Delete `Forms/RtlSpikeForm.cs`, the `--spike` and `--preview=` branches in `Program.cs`, the DEBUG spike button in `MainForm`, `Strings.RtlSpike`, and `ComingSoonPage` (+ Designer). Update `README.md` (remove `--spike`/`--preview` usage) and the references in `docs/design-and-plan.md`. Keep `docs/rtl-spike.md` and `docs/rtl-smoke-results.md` as history, with a note that the spike code was removed and the redesign supersedes the provisional choices.

## 12. Risks

| Risk | Mitigation |
|---|---|
| Private fonts not picked up by some native control (GDI vs GDI+) | Font spike in phase 1 before anything depends on it; Segoe UI fallback |
| 150% at 1366×768 (~910×485 logical) too tight for the repair page | Compact stepper, pinned header, scrolling tab content, column priority; checked in phase 7, not only at the end |
| DataGridView badge painting and RTL cell painting quirks | Painting confined to `Grids`; verified in phase 4 |
| Owner-drawn controls blurry at DPI change | Draw from `DeviceDpi`; icons re-rendered on `DpiChanged` |
| AntdUI button styling not fully themeable | Fall back to per-button properties from `Theme`; no fork |
| Q22 signature change ripples through tests | Mechanical call-site update; tests keep their intent |
