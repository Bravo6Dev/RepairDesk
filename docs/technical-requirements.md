# RepairDesk — Technical Requirements

Status: approved baseline, with explicitly delegated implementation choices.

## 1. Stack and runtime
- C# 14, .NET 10, Windows Forms (`net10.0-windows`). Native Windows desktop application; no HTTP API, web frontend or mobile app.
- EF Core 10, PostgreSQL, compatible Npgsql EF Core provider, LINQ, EF Core migrations.
- PostgreSQL runs in one standalone Docker container, started with `docker run`, with a named persistent volume. No Docker Compose; do not containerize the desktop application. Configurable connection string; a native or remote PostgreSQL instance must also work. Document setup, migrations and startup in README. Keep credentials out of source control; bind local development database port to loopback by default.
- AntdUI plus native WinForms controls. The instructor approved RDLC through `ReportViewerCore.WinForms` 15.1.34. Keep report data queries independent of rendering and load only embedded report definitions in Presentation. See [the reporting decision](adr/0003-rdlc-reporting.md).

## 2. Architecture
Use simple three-layer architecture with lightweight DDD, not full Clean Architecture.

| Project | Responsibility |
|---|---|
| RepairDesk.Presentation | Forms, UserControls, navigation, binding, Arabic UI, composition root |
| RepairDesk.Business | Domain entities and behavior, enums, application/business services, DTOs, business errors and validation |
| RepairDesk.DataAccess | DbContext, EF configurations, migrations and persistence implementation |

Logical call flow: Presentation → business services → EF Core persistence → PostgreSQL. Choose a practical compile-time dependency arrangement without circular references. For example, keep domain entities in Business, define a minimal persistence boundary there and implement it in DataAccess; alternatively place behavior-rich entities in DataAccess if that allows Business services to use DbContext directly and keeps the three-project arrangement simple. Prefer the latter direct-DbContext approach if no abstraction is needed; explain the chosen arrangement. Presentation may reference DataAccess at the composition root only. Do not put business rules in Forms or EF configuration classes. No CQRS, MediatR, generic repositories, additional Unit of Work, microservices or distributed locks. EF Core already provides change tracking and unit-of-work behavior. Use dependency injection where useful, without unnecessary interfaces.

## 3. Lightweight DDD and EF mapping
- Behavior-rich entities: use constructors/factories and named domain methods for meaningful state changes (e.g. AssignTechnician, RecordDiagnosis, ApproveEstimate, StartRepair, CompleteRepair, Deliver, ConsumeStock, RecordPayment). Names and aggregate boundaries are agent decisions.
- Prefer private setters, controlled collections and read-only exposure where useful. Avoid public mutation of status, quantities and financial totals. Enforce local invariants inside entities; coordinate cross-entity rules and transactions in business services. No domain events or value-object hierarchy unless clearly justified.
- Prefer dedicated `IEntityTypeConfiguration<T>` per entity; apply with `ApplyConfigurationsFromAssembly`. Keep table/column mappings, lengths, precision, indexes, FK/delete behavior and concurrency configuration in Fluent API, not scattered mapping attributes.
- Model relationships through navigation properties and explicit FK properties where useful. Configure with typed navigation expressions (`HasOne(x => x.Device).WithMany(x => x.RepairOrders).HasForeignKey(x => x.DeviceId)`). Explicit join entity for repair parts, holding quantity and price snapshots. Avoid string-based relationship mappings and unintended shadow FKs. Specify delete behaviors deliberately.
- Choose identifiers, naming conventions, types, lengths, indexes and exact schema based on the business reference. Use `decimal` and appropriate PostgreSQL numeric precision for LYD; choose and document rounding/scale consistently. Use consistent timestamp policy (prefer UTC persistence with local display). Strings for phone numbers, serial numbers and human-entered descriptions. Use enums for finite lifecycle states.
- Use short-lived DbContext per operation/unit of work, not a singleton or one context shared across concurrent operations. Avoid blocking the UI; use async database calls where appropriate. No lazy-loading-driven UI or N+1 queries. Use LINQ projection and `AsNoTracking` for read-only views and report data; server-side filtering, aggregation and ordering where possible.

## 4. Data integrity and concurrency — mandatory
Application validation improves UX; database constraints enforce integrity even with multiple app instances.
- Use PostgreSQL FKs, unique indexes, required columns and check constraints (nonnegative stock and money, positive quantities and payments, etc.) where appropriate. Do not rely solely on pre-insert existence checks.
- Prefer PostgreSQL `xmin` mapped as a concurrency token for mutable rows/aggregate roots. Handle `DbUpdateConcurrencyException` with rollback, fresh data and Arabic conflict feedback; no blind retry of stale user input. Ensure edits based on old UI data carry the original concurrency token or equivalent protection.
- Stock quantity, movement and repair-part usage must commit atomically. Protect stock with optimistic concurrency or a conditional atomic update checking availability; never allow negative stock. Return/reversal operations also atomic. Opening stock must have a matching movement.
- Payment recording must serialize competing writers on the same invoice (e.g. update a concurrency-protected invoice balance/root in the same transaction or lock its row before reading and adding payment). Merely summing child payments then inserting under ordinary Read Committed is insufficient. Prevent overpayment and protect delivery against simultaneous invoice/payment changes.
- Enforce one invoice per repair via unique FK/index. Enforce at most one active repair per device using a PostgreSQL partial unique index covering all nonterminal statuses. Completed but undelivered is still active. Use database sequence/unique constraint for generated repair number; gaps acceptable unless business changes.
- Status changes and status-history entries are atomic. Changes to repair parts, costs, invoice creation and delivery must coordinate on the repair root to prevent concurrent operations bypassing lifecycle checks. If child changes rely on a root token, actually update the root in the transaction; reading its token alone does not protect it.
- Transactions span all related writes, not user interaction. A single SaveChanges can suffice when atomicity/concurrency are guaranteed; use explicit transactions where multiple database steps are needed. Translate known database constraint violations into clear business errors. Do not silently swallow failures.

## 5. UI / localization
- Arabic throughout visible UI, validation, errors and eventual reports; RTL layout, right-side navigation. English code, schema and technical docs. Currency LYD.
- Use AntdUI wherever the control demonstrably works in Arabic/RTL; native WinForms fallback for any broken control. No AntdUI fork or complex custom controls. Use `RightToLeft` and `RightToLeftLayout` where supported; configure individual controls as needed. Unified typography, colors, spacing, tables, status labels and dialogs.
- Verify on Windows with actual Arabic input, mixed Arabic/Latin identifiers, cursor/selection, grid column order and scrolling, dropdowns, dates, navigation, dialogs, DPI/resizing and designer compatibility. Do not assume library-wide RTL support. Choose controls based on observed behavior; exact mapping is delegated.
- Use straightforward navigation and reusable forms/controls where beneficial. Provide loading, empty, validation and error states; prevent accidental repeated submissions while saving (not a substitute for DB protection).

## 6. Verification and delivery
- Prioritize working end-to-end features over architecture ceremony. Recommend xUnit for domain tests; integration tests against real PostgreSQL for EF mappings, migrations, constraints, transaction rollback and concurrent writes. Test at least last-item stock race, concurrent overpayment, duplicate active repair/invoice, conflicting status transitions and delivery guards. Do not use EF InMemory as evidence for PostgreSQL-specific behavior.
- Provide reproducible database setup, migration commands, demo/seed data strategy, login setup if applicable, build/run instructions, and manual RTL smoke-test results. Never seed real customer data or commit passwords. Store login passwords as salted hashes, not plaintext; simple local login, no complex roles.
- Use stable compatible packages; select exact versions and document them. Charts library (LiveCharts2 previously suggested), DI registration style, solution layout and test tooling details are implementation choices, not hard dependencies. Prefer minimal dependencies.
- Agent should inspect the repository, propose a concise implementation plan/schema, then implement in sensible vertical slices. Surface genuine business ambiguities rather than silently expanding scope. Report actual verification and any untested Windows/reporting behavior; do not claim successful UI tests without running them.

Companion: `project-reference.md` is the business source of truth. Where a detail is not specified, choose the simplest consistent solution and document consequential assumptions.
