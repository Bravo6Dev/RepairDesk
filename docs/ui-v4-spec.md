# Spec: align RepairDesk with Final Prototype V4

Status: **approved** (23 December 2026). Visual and interaction reference: `docs/prototype/repairdesk-final-v4.html`.

The approved V4 design supersedes the earlier self-defined UI requirements, including issue #11 and the dashboard and report lists in the project reference.

## Problem Statement

Staff approved a new design, Final Prototype V4, after reviewing RepairDesk. The application does not match it: navigation, palette, dashboard and several screens differ; reception is a modal; there is no Technician page; and there is no way to see and print all of one Customer's Invoices, or to print an Invoice at all.

## Solution

Restyle and rearrange the Windows Forms application to match V4 as closely as WinForms allows, and add the few things V4 introduces: a delivered-devices chart, a Technician page, Customer Activity (حركة الزبائن), and printing with PDF export. Business rules, lifecycle, concurrency and database stay as they are. This supersedes the visual decisions of issue #11 where they differ.

## User Stories

### Shell
1. As a Staff member, I want seven navigation entries in the approved order and grouping, so that I find each area quickly.
2. As a Staff member, I want the active entry filled in brand color, so that I know where I am.
3. As a Staff member, I want a top header with the current location and today's date, so that I keep my bearings.
4. As a Staff member, I want my name and photo in the sidebar, with Settings, logout and collapse beside them, so that nothing I use today is lost.
5. As a Staff member, I want search terms, filters, selection and scroll position kept when I return from a detail page, so that I continue where I left off.
6. As a Staff member, I want the existing keyboard shortcuts and unsaved-change guards, so that I work as before.
7. As a Staff member, I want every action reachable at 1366×768 and 150% scaling, so that nothing is clipped.

### Dashboard
8. As a Staff member, I want cards for active, awaiting approval, in progress and ready for delivery, so that I see the workload.
9. As a Staff member, I want each card to open the orders list with that filter and the same count, so that the figures can be trusted.
10. As a Staff member, I want a chart of devices delivered in the last seven days, so that I see recent output.
11. As a Staff member, I want the same chart by month for the current year, so that I see the longer trend.
12. As a Staff member, I want days and months with no deliveries shown as zero, so that gaps are visible.
13. As a Staff member, I want the total for the chosen period, so that I do not add bars myself.
14. As a Staff member, I want the latest Repair Orders with "عرض الكل", so that I can jump to recent work.

### Reception
15. As a Staff member, I want reception as a page, so that I have room and no nested dialogs.
16. As a Staff member, I want to search and pick an existing Customer and Device, or enter new ones, so that records are not duplicated.
17. As a Staff member, I want device type, manufacturer, model, serial number and Reported Issue validated as today, so that records stay complete.
18. As a Staff member, I want a retry after a partial failure to reuse what was saved, so that nothing is created twice.
19. As a Staff member, I want to cancel and be warned about unsaved input, so that I do not lose it by accident.
20. As a Staff member, I want reception pre-filled when I start it from a Customer's Device, so that I do not retype.

### Repair Orders
21. As a Staff member, I want live search and quick filters with counts, active selected first, so that I find an order fast.
22. As a Staff member, I want number, Customer, Device, status badge, Technician, received date and an open action, so that the list matches V4.
23. As a Staff member, I want a detail page header with number, status, Customer, Device, Technician and received date, so that I know what I am working on.
24. As a Staff member, I want the four tabs and every current lifecycle, approval, parts, labor, invoice, payment and delivery action, so that nothing is lost in the redesign.
25. As a Staff member, I want a right-to-left circle stepper in the History tab, so that I see how far the order has come.
26. As a Staff member, I want a cancelled order to show where it was cancelled and no later stage as done, so that the stepper does not mislead.
27. As a Staff member, I want a reopened order to show in-progress as current and completed as not done, so that the stepper reflects reality.
28. As a Staff member, I want an activity table with status, who, date and time, newest first, so that I can audit changes.
29. As a Staff member, I want cancellation, revision and reopening reasons shown below the history table when there are any, so that decisions are explained.
30. As a Staff member, I want the Approvals still listed, so that I can show what the Customer accepted.
31. As a Staff member, I want to print the Invoice from the order, so that the Customer gets a copy.

### Customers
32. As a Staff member, I want the list to show only name, phone, email and address, so that it holds personal data.
33. As a Staff member, I want search, add, edit and delete, so that I can manage Customers.
34. As a Staff member, I want Devices and repair history on the Customer's page, so that they remain available.

### Inventory
35. As a Staff member, I want cards for part count, purchase value, low stock and out of stock, so that I see stock health.
36. As a Staff member, I want search and filters for all, low, out and available, so that I can narrow the list.
37. As a Staff member, I want numeric quantity and a status badge without progress bars, so that the list is clean.
38. As a Staff member, I want a part page with stock and prices, value at purchase, potential selling value and unit margin, so that I understand its worth.
39. As a Staff member, I want edit, stock-in and delete actions, so that I can maintain the part.
40. As a Staff member, I want movements with date, time, type, quantity, Staff and repair number or reason, so that I can trace stock.

### Technicians
41. As a Staff member, I want cards for Technician count, active orders and completions this month, so that I see the team.
42. As a Staff member, I want name, phone, specialization, active, completed this month and a details action, without avatars, so that the list matches V4.
43. As a Staff member, I want a Technician page with avatar, identity, edit, delete and three counts, so that I can review one person.
44. As a Staff member, I want completions per week of the current month, so that I see the rhythm of work.
45. As a Staff member, I want that Technician's Repair Orders, openable from the page, so that I can follow them.
46. As a Staff member, I want no average repair duration anywhere, so that the approved decision holds.

### Reports
47. As a Staff member, I want six reports grouped financial, operational and inventory, so that I find the one I need.
48. As a Staff member, I want each report's own filters, summary total and table, so that results are clear.
49. As a Staff member, I want to preview, print and export to PDF all six reports and every Invoice as Arabic A4 portrait, so that I can hand them over.

### Customer Activity
50. As a Staff member, I want to search Customers by name, ignoring alef variants, so that spelling does not hide anyone.
51. As a Staff member, I want phone and invoice count in the matches, so that I pick the right one among identical names.
52. As a Staff member, I want only the selected Customer's Invoices, so that no one else's data appears.
53. As a Staff member, I want the Invoice count, total paid and total Outstanding Balance, so that I see where the Customer stands.
54. As a Staff member, I want each Invoice separate, with number, date, Customer, Device, Technician, parts, quantities, unit prices, parts cost, labor, Discount, total, paid, Outstanding Balance and payment status, so that it is complete.
55. As a Staff member, I want total, paid and Outstanding Balance emphasized in that order, so that the result is obvious.
56. As a Staff member, I want to select one, several or all Invoices, so that I choose what to print.
57. As a Staff member, I want to print or export the selected or all Invoices, so that I can give the Customer paper or one PDF.
58. As a Staff member, I want each Invoice to start on a new page and long ones to continue without losing rows, so that pages can be handed out.
59. As a Staff member, I want a clear message for a Customer without Invoices, so that an empty screen is not mistaken for a failure.

## Implementation Decisions

### General
- Native WinForms and the existing design system, extended. AntdUI only where already proven. No new UI framework, chart library or second reporting engine. No schema change or migration.
- Theme tokens take the V4 palette. Almarai on screen. Icons are one outline set matching V4.
- Services and queries stay in Business; no queries in forms or controls. Money is decimal; day, month and year boundaries follow the existing Africa/Tripoli reporting calendar.
- V4's mock data, calculations and JavaScript are not requirements. V4 has no login, settings, Customer page, or most dialogs: those are restyled, not redesigned.
- The role label "مدير النظام" is omitted; the application has no roles.

### Dashboard
- Active: not Delivered or Cancelled. Awaiting approval, in progress and ready: the AwaitingApproval, InProgress and Completed statuses.
- Delivered chart: Repair Orders with status Delivered, bucketed by delivery time. Seven days means today and the six before it; year means January to December of the current year, future months zero. Time runs left to right, as in V4.
- The snapshot changes to these figures. Revenue, low stock, completed-this-month, status distribution and revenue trend leave the screen, and the completed-this-month filter chip goes with them.

### Repair Order detail
- Opens on the tab matching the status, as today.
- Stepper: stages before the current one are done; Delivered marks all six done. Cancelled: stages before the one it was cancelled from are done, that stage is marked cancelled, later ones muted.
- The Approvals list moves to the parts-and-cost tab. Cancellation, revision and reopening reasons appear below the history table only when applicable. The history table keeps exactly four columns.
- Payment entry is inline on the billing tab as in V4, pre-filled with the Outstanding Balance.

### Customers, Inventory, Technicians
- The customer list item gains the address. Device count leaves the screen.
- Inventory statuses: out = 0; low = above 0 and at or below the minimum; available = above the minimum. Purchase value = sum of quantity × purchase price. Category stays in forms and search, not in the list.
- The stock movement item gains the linked repair number. Manual adjustment is hidden; the service, records and history badge stay.
- Technician active = assigned and not Completed, Delivered or Cancelled. Completed this month = completion time in the current month. Weeks are days 1–7, 8–14, 15–21, 22–28 and 29 to month end, up to today.

### Reports and printing
- Entries: revenue by period, outstanding invoices, Customer Activity, technician performance, most-used parts, low stock. Queries behind the two removed reports are not deleted.
- Revenue keeps its day or month grouping.
- Technician performance shows active, completed and delivered for the period: active among those received in it, completed and delivered by their own times. No average.
- Most-used parts adds the value of net used quantity at the saved selling prices.
- All six reports and Invoices support both printing and PDF export through RDLC, on the infrastructure of issue #36. Customer Activity's printed form is the Invoice layout.
- Printed reports use Tahoma; this is approved for print only. The application UI uses Almarai throughout.
- One invoice layout serves Customer Activity and the print button on the billing tab: A4 portrait, right to left, page break between invoices, repeating column headers, newest first. The renderer returns PDF bytes, used for direct export; preview and printing use the same layout.
- Customer Activity selects by customer identifier. A new read query returns that Customer's invoices with stored amounts and lines, Device and Technician. No price is recalculated from the catalog. "Outstanding Balance" shows on screen as «المتبقي».

### Delivery order
Each phase is reviewed visually before the next.

0. Clear the dependencies below.
1. Theme and shell.
2. Dashboard.
3. Reception and orders list.
4. Repair Order detail and invoice printing.
5. Customers.
6. Inventory.
7. Technicians.
8. Reports.
9. Customer Activity.
10. Verification and documentation: project reference, glossary (Customer Activity), RTL results.

## Testing Decisions

Tests check what Staff would observe, not control internals. Three seams:

1. **Business services and queries on real PostgreSQL**: delivered aggregation, boundaries and zero periods; KPI counts equal their filtered lists; history attribution and timestamps; duplicate names and invoice isolation; invoice totals with partial and full payment; Customer without Invoices; Technician statistics; inventory statuses and values.
2. **Report renderer** (data in, PDF bytes out): each layout renders without warnings, including empty data; N invoices give at least N pages; a long invoice paginates.
3. **Pure presentation logic**: stepper states (including cancelled and reopened), invoice selection and select-all, the list of six reports.

All existing tests stay; those for removed screen figures change with the queries they cover.

Manual checks on Windows: Arabic RTL, mixed text, Almarai, 1366×768 and 1920×1080 at 100, 125 and 150%, keyboard, loading, empty and error states, navigation restoration, print preview and PDF. Screenshots of every redesigned screen are compared with V4. A build alone is not acceptance; unrun checks are recorded as not run.

## Dependencies before implementation

State on 23 December 2026, 01:00. RDLC work was in progress, so check it again before starting.

1. **PR #41 is open and not merged.** Its earlier conflict with `main` (in the test project file) has been resolved by merging `main` into `integration/rdlc-36`; GitHub now reports it mergeable. It has no automated checks.
2. **Verify #37 to #39 on the merged branch** before merging: the PR's recorded build and test result covers #37 only, and its summary has not been updated for #38 and #39.
3. **Preserve all RDLC work** in its branches and temporary worktrees. Do not delete, reset or overwrite it.
4. **Acceptance criteria still open:**
   - #40: manual Windows checks of the preview button, date filters, preview window, right-to-left and mixed text, pagination, printing and PDF export are not run; the README does not yet explain how to add the next report or the single-file publish limitation.
   - #38: the layout has not been opened in the Visual Studio 2022 RDLC designer.
   - #39: actual printing and saving through the file dialog were not run; some viewer accessibility text stays in English.

Reporting work (billing-tab printing, reports, Customer Activity) is blocked until PR #41 is merged. Other phases do not depend on it.

## Requirement sources

- **Instructor:** the only instructor decision recorded in the repository is the approval of RDLC (issue #36). No dashboard figure, report or screen is recorded as instructor-mandated.
- **Project reference:** states the university goal of demonstrating EF Core relationships, LINQ queries, real business behavior and useful reports, without attributing individual items to the instructor. Its dashboard list, report list and average repair duration are superseded by V4, and it will be updated.

## Out of Scope

Schema changes; new business rules; dark mode; roles; manual stock adjustment in the UI; removing underlying queries or services; export formats other than PDF; center details or logo on printouts; demo data (issue #29).

## Further Notes

- The prototype was checked by content: seven navigation entries in order; exactly six reports, including Customer Activity (customer search, select all, print selected); one full-width delivered-devices chart; a history table with the four approved columns. It has no stock progress bars, Technician list avatars or average-duration figure.
- Its browser printing, mock data and calculations are demonstrations only.
