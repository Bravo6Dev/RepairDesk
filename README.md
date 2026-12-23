# RepairDesk

University desktop app for managing a PC repair center. C# 14 / .NET 10 / Windows Forms, EF Core 10 + PostgreSQL. Arabic RTL UI, English code, currency LYD.

Design and rules: `AGENTS.md`, `docs/technical-requirements.md`, `docs/design-and-plan.md`.

## Prerequisites

- .NET SDK 10.0.405 (pinned in `global.json`, `rollForward: latestFeature`)
- Docker (for the local PostgreSQL), or any reachable PostgreSQL 16+

## 1. Start PostgreSQL (standalone container)

Choose a password yourself and pass it through an environment variable. Never commit it.

PowerShell:

```powershell
$env:POSTGRES_PASSWORD = "<choose-a-strong-password>"
docker run -d --name repairdesk-postgres `
  -e POSTGRES_USER=repairdesk -e POSTGRES_PASSWORD -e POSTGRES_DB=repairdesk `
  -p 127.0.0.1:5436:5432 `
  -v repairdesk-pgdata:/var/lib/postgresql `
  postgres:18.7
```

bash:

```bash
export POSTGRES_PASSWORD='<choose-a-strong-password>'
docker run -d --name repairdesk-postgres \
  -e POSTGRES_USER=repairdesk -e POSTGRES_PASSWORD -e POSTGRES_DB=repairdesk \
  -p 127.0.0.1:5436:5432 \
  -v repairdesk-pgdata:/var/lib/postgresql \
  postgres:18.7
```

- The port is bound to loopback (`127.0.0.1`) only. Host port 5436 avoids clashing with other local PostgreSQL instances; change it freely.
- Data lives in the named volume `repairdesk-pgdata` (PostgreSQL 18 images keep data under `/var/lib/postgresql`).
- Stop/start later with `docker stop repairdesk-postgres` / `docker start repairdesk-postgres`.
- A native or remote PostgreSQL works too: just point the connection string at it.

## 2. Connection string

The connection string is never hardcoded. It is read from, in order:

1. environment variable `REPAIRDESK_CONNECTION`
2. user-secrets key `ConnectionStrings:RepairDesk` (project `RepairDesk.DataAccess`)

```powershell
# environment variable (current shell)
$env:REPAIRDESK_CONNECTION = "Host=127.0.0.1;Port=5436;Database=repairdesk;Username=repairdesk;Password=$env:POSTGRES_PASSWORD"

# or user-secrets (stored outside the repo)
dotnet user-secrets set "ConnectionStrings:RepairDesk" "Host=127.0.0.1;Port=5436;Database=repairdesk;Username=repairdesk;Password=<password>" --project src/RepairDesk.DataAccess
```

## 3. Migrations

`dotnet-ef` is pinned in `dotnet-tools.json`.

```powershell
dotnet tool restore

# apply migrations to the database in REPAIRDESK_CONNECTION
dotnet tool run dotnet-ef database update --project src/RepairDesk.DataAccess

# add a migration after changing the model
dotnet tool run dotnet-ef migrations add <Name> --project src/RepairDesk.DataAccess --output-dir Migrations
```

The design-time factory (`RepairDbContextFactory`) uses the same connection-string resolution.

The `StaffPhoneSignIn` migration clears old username-based staff accounts. If any old account is referenced by repair, stock, or payment history, PostgreSQL rolls back the migration. To start fresh in that case, point `REPAIRDESK_CONNECTION` at a new empty database and keep the old database for its history.

The `StaffProfilePhoto` migration adds an optional photo to existing staff accounts. Apply it before running the updated app. Rolling it back drops saved profile photos.

The `BcryptPasswordHash` migration replaces the stored password format and **deletes all staff accounts** (with their profile photos); create the first account again after it. It fails on a database where payments, approvals, status history or stock movements reference a staff account: drop and recreate that database.

## 4. Build, test, run

```powershell
dotnet build RepairDesk.slnx
dotnet test
```

Integration tests run against real PostgreSQL. Set `REPAIRDESK_TEST_CONNECTION` to a connection string for the **server** (database `postgres` is fine) whose user may `CREATE DATABASE`. It must **not** point at the application database: the fixture refuses a connection whose database name equals the application one (the `REPAIRDESK_CONNECTION` / user-secrets value), and only ever drops databases named `repairdesk_test_*`. Each run creates a uniquely named, migrated database (`repairdesk_test_<guid>`) and drops it afterwards. If the variable is unset, integration tests are skipped with a message and only the unit tests run.

```powershell
$env:REPAIRDESK_TEST_CONNECTION = "Host=127.0.0.1;Port=5436;Database=postgres;Username=repairdesk;Password=$env:POSTGRES_PASSWORD"
dotnet test
```

Walkthrough of the acceptance scenarios and the tests behind them: `docs/acceptance-walkthrough.md`. Manual Arabic/RTL results, including what has not been run (DPI matrix, clean-machine font check): `docs/rtl-smoke-results.md`.

Run the app: `dotnet run --project src/RepairDesk.Presentation` (needs the connection string from step 2 and a reachable database).

On start the app applies pending migrations (loading state shown). If the connection string is missing or invalid, the database is unreachable, or a migration fails, an Arabic error screen explains which case it is and offers retry; no connection details are shown (only the exception type and SQLSTATE go to the debugger output, never messages or connection strings). Retry re-reads user-secrets, but an environment variable changed after launch is only picked up after restarting the app. With no staff account, it asks for the first employee’s display name, local Libyan mobile number, and password. Later sign-ins use the phone number and password. Enter 10 digits starting with 091, 092, 093, or 094. Arabic and Persian digits are normalized to ASCII, and the display name is used in staff history.

### Demo data

The demo command requires a first Staff Account and an otherwise empty database. Start the app once, create the first account and close the app. The command uses that account to attribute demo activity and creates 4 customers, 8 devices, 2 technicians, 4 spare parts and 8 repairs covering every status. The demo includes part usage, two invoices, partial and full payments and a delivery. Run the seed against the same database:

```powershell
dotnet run --project src/RepairDesk.Presentation -- --seed-demo
```

It applies pending migrations first, prints the created counts and exits with code 0. It refuses (exit code 1) when there is no staff account yet or when customers, technicians, spare parts or repairs already exist; it never deletes anything and never runs implicitly. Its output goes to the console it was started from. It is also available in Release builds. A mid-way failure can leave partial demo data: drop and recreate the database to start over.

After login, the maximized window opens on the dashboard. The right sidebar lists Dashboard, Receive Device, Repair Orders, Customers, Inventory, Technicians and Reports. Settings, logout and the switch to the icon rail are next to the staff profile. Reception opens as a page where you can select existing customer and device records or register new ones.

On lists, Ctrl+F focuses search, Ctrl+N creates a record, Enter opens the selected row, Delete asks for confirmation where supported, and F5 refreshes. Esc returns from a detail page. Search, filters, selection and scroll position are preserved when you return to a list.

### Printing and PDF

Open Reports for Revenue by Period, Outstanding Invoices, Customer Activity, Technician Performance, Most-Used Parts and Low Stock. Use the report's print action to open the RDLC preview, then print or save as PDF. Customer Activity lets you preview, print or export a selection of one or more invoices. You can also preview and export an issued invoice directly from a repair order's billing tab. The embedded layouts use Arabic A4 portrait pages. Each invoice in a batch starts on its own page.

## Package versions

| Project | Package | Version |
|---|---|---|
| DataAccess | Microsoft.EntityFrameworkCore | 10.0.16 |
| DataAccess | Microsoft.EntityFrameworkCore.Relational | 10.0.16 |
| DataAccess | Microsoft.EntityFrameworkCore.Design (build-time only) | 10.0.16 |
| DataAccess | Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| DataAccess | BCrypt.Net-Next | 4.2.0 |
| DataAccess | Microsoft.Extensions.DependencyInjection | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration.UserSecrets | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration.EnvironmentVariables | 10.0.16 |
| Business | [SkiaSharp](https://www.nuget.org/packages/SkiaSharp/4.159.0) | 4.159.0 |
| Presentation | AntdUI | 2.4.24 |
| Presentation | Microsoft.Extensions.DependencyInjection | 10.0.16 |
| Presentation | ReportViewerCore.WinForms | 15.1.34 |
| Tests | Microsoft.NET.Test.Sdk | 17.14.1 |
| Tests | xunit | 2.9.3 |
| Tests | xunit.runner.visualstudio | 3.1.5 |
| Tool | dotnet-ef | 10.0.16 |
| Docker | postgres | 18.7 |

`Microsoft.EntityFrameworkCore.Relational` is referenced explicitly so every project resolves the same version as the Npgsql provider's transitive dependency.

The optional Microsoft RDLC Report Designer extension for Visual Studio 2022 is for editing report layouts. The WinForms viewer is created in code. See [the reporting decision](docs/adr/0003-rdlc-reporting.md).
