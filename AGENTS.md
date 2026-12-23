# RepairDesk

University desktop app for managing a PC repair center. C# 14 / .NET 10 / Windows Forms (AntdUI + native), EF Core 10 + PostgreSQL. Arabic RTL UI, English code, currency LYD.

## Authoritative references

Read before any design or implementation work:

- `docs/technical-requirements.md`: stack, architecture, data-integrity and concurrency rules (mandatory).
- `docs/project-reference.md`: business source of truth.

Approved decisions are not reopened without a concrete justification. Surface genuine ambiguities instead of silently expanding scope. The instructor approved RDLC. Keep report queries independent of rendering and render only Presentation's embedded definitions. See [the reporting decision](docs/adr/0003-rdlc-reporting.md).

## Solution layout

```
src/RepairDesk.Presentation   WinForms forms/controls, navigation, Arabic UI, composition root
src/RepairDesk.Business       business services, DTOs, business errors, validation
src/RepairDesk.DataAccess     behavior-rich entities, DbContext, IEntityTypeConfiguration<T>, migrations
tests/RepairDesk.Tests        xUnit domain tests + integration tests on real PostgreSQL
```

Dependencies: Business -> DataAccess; Presentation -> Business, and DataAccess at the composition root only. No cycles. Final arrangement is confirmed in the design review.

## Rules

- Simple three-layer, lightweight DDD. No CQRS, MediatR, generic repositories, extra Unit of Work, domain events or value-object hierarchies.
- Use EF Core directly. Short-lived `DbContext` per operation; async DB calls; no lazy loading; `AsNoTracking` + projection for read-only views.
- Entities: constructors/factories, named domain methods, private setters, read-only collections. No business rules in Forms or EF configuration.
- Mapping only via Fluent API in one `IEntityTypeConfiguration<T>` per entity, applied with `ApplyConfigurationsFromAssembly`. Typed navigation expressions, deliberate delete behavior, no shadow FKs.
- DB constraints enforce integrity (FKs, unique/partial indexes, check constraints); app validation is for UX only. Concurrency via `xmin` tokens; handle `DbUpdateConcurrencyException` with Arabic feedback, no blind retry. Stock, payments, status history and delivery follow section 4 of the technical requirements.
- Money is `decimal` (LYD); timestamps persisted as UTC.
- Arabic for all visible text; verify RTL behavior of each AntdUI control on Windows, fall back to native WinForms where broken. Never claim a UI test passed without running it.
- Tests: no EF InMemory as evidence for PostgreSQL behavior. Integration tests run against real PostgreSQL.
- Prefer minimal dependencies; document exact package versions. Never commit passwords, connection secrets or real customer data. Passwords are salted hashes.
- Work in vertical slices; prioritize working end-to-end features over ceremony.

## Commands

```
dotnet build RepairDesk.slnx
dotnet test
```

PostgreSQL runs in one standalone Docker container (`docker run`, named volume, port bound to loopback). No Docker Compose. Setup and migration commands go in `README.md`.

## Git

Remote: https://github.com/Bravo6Dev/RepairDesk.git (branch `main`). Do not commit or push unless asked.
