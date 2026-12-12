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

Run the app (UI arrives in a later slice): `dotnet run --project src/RepairDesk.Presentation`.

## Package versions

| Project | Package | Version |
|---|---|---|
| DataAccess | Microsoft.EntityFrameworkCore | 10.0.16 |
| DataAccess | Microsoft.EntityFrameworkCore.Relational | 10.0.16 |
| DataAccess | Microsoft.EntityFrameworkCore.Design (build-time only) | 10.0.16 |
| DataAccess | Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| DataAccess | Microsoft.Extensions.DependencyInjection | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration.UserSecrets | 10.0.16 |
| DataAccess | Microsoft.Extensions.Configuration.EnvironmentVariables | 10.0.16 |
| Tests | Microsoft.NET.Test.Sdk | 17.14.1 |
| Tests | xunit | 2.9.3 |
| Tests | xunit.runner.visualstudio | 3.1.5 |
| Tool | dotnet-ef | 10.0.16 |
| Docker | postgres | 18.7 |

`Microsoft.EntityFrameworkCore.Relational` is referenced explicitly so every project resolves the same version as the Npgsql provider's transitive dependency.
