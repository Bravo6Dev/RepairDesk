# RepairDesk V4: gap analysis and conflicts

Compared: the current application (branch `refactor/business-feature-folders`, plus `integration/rdlc-36` for reporting) against the V4 prototype and the redesign brief. Read from code; the application was not run.

Change type: **P** Presentation only, **D** DTO extension, **Q** new or changed read query, **R** reporting. No database change or migration is needed.

## Gaps

| Area | Today | V4 needs | Type |
|---|---|---|---|
| Theme | #3D251E sidebar, accent-bar selection | V4 palette, filled selected item, 12px cards, dotted badges, taller rows | P |
| Shell | 6 modules, collapse, Settings, Logout, breadcrumb | 7 entries, brand, section captions, profile block, top header with date | P |
| Dashboard | Active, completed this month, revenue, low stock; status and revenue charts | 4 lifecycle KPIs, delivered-devices chart, latest 5 orders | Q, D, P |
| Reception | Modal dialog | Full page with the same workflow | P |
| Orders list | Filters and counts exist; reported issue column | V4 columns and open action | P |
| Order detail | Stepper above tabs; history grid with from, to, note | Stepper inside History; 4-column table, newest first | P |
| Customers | Name, phone, email, device count | Name, phone, email, address | D, P |
| Inventory list | Low-stock checkbox; category column | 4 KPI cards, 4 filters, purchase price | P |
| Part detail | No financial panel; no repair reference | Financial values, repair number on movements | D, Q, P |
| Technicians list | All-time completed, average duration | Summary cards, completed this month, no average | D, Q, P |
| Technician detail | Does not exist | New page | Q, D, P |
| Reports | 8 entries, no printing on this branch | 6 entries, printing | P, R |
| Customer Activity | Does not exist | Customer search, invoices, selection, print, PDF | Q, D, R, P |
| Invoice printing | Does not exist | Print from the Repair Order | R, P |

## Differences from earlier decisions

V4 supersedes the earlier self-defined requirements, so these are recorded, not open. Instructor-mandated items, dependencies and the RDLC state are in the spec.

| # | Difference | Effect |
|---|---|---|
| 1 | Project reference dashboard figures (completed this month, revenue, low stock, status distribution, revenue trend). | Removed. |
| 2 | Repair Invoice, Repairs by Status and Customer Repair History reports, and average repair duration. | Removed from the screen; queries stay. |
| 3 | Issue #11 has no printing. | Printing and PDF export added; there was no invoice printing to preserve. |
| 4 | Issue #11 offers manual stock adjustment. | Hidden, so a wrong stock count cannot be corrected from the application. |
| 5 | Issue #11 charts read right to left. | V4 draws time left to right. |
| 6 | Issue #11 "completed this month" drill-down. | Filter chip removed with its KPI. |
| 7 | V4 reception has no device type or existing-device choice and merges brand with model. | Current fields stay. |
| 8 | Technician "active" excludes Completed; the dashboard Active Repair includes it. | The two cards can differ. |
| 9 | Inventory "low stock" excludes out-of-stock; the Low Stock report includes it. | Both as V4 shows. |
| 10 | Invoice device, customer and Technician names are read live; only amounts and lines are snapshots. | A reprint can show a different Technician if reassigned before Delivery. |

## Risk

Secondary text #8B7C72 on white is about 4:1 contrast, below the 4.5:1 guideline for small text. It is the approved color and is used as given.
