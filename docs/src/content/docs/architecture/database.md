---
title: Database and EF Core 10
description: 16-table SQL Server Express schema, Mermaid ERD, Fluent API conventions, migrations, and SQLite test parity.
---

FitnessHome stores all operational data in SQL Server Express (`[fitness-home]`) using Entity Framework Core 10 code-first migrations (`InitialCreate` and `CompleteOperationsAndSecurity`). Automated integration tests run the same `FitnessHomeDbContext` and Fluent API model against in-memory SQLite.

## Entity relationship diagram

```mermaid
erDiagram
    accounts ||--o{ user_sessions : "has"
    trainers ||--o{ membership_plans : "leads"
    trainers ||--o{ class_schedules : "teaches"
    trainers ||--o{ feedbacks : "receives"
    trainers ||--o{ inquiries : "answers"
    membership_plans ||--o{ plan_benefits : "includes"
    membership_plans ||--o{ members : "assigned to"
    membership_plans ||--o{ member_groups : "packs"
    membership_plans ||--o{ class_schedules : "scheduled for"
    membership_plans ||--o{ plan_purchases : "purchased in"
    members ||--o| member_assessments : "tracked by"
    members ||--o{ member_assessment_history : "logs snapshots"
    members ||--o{ member_groups : "placed in"
    members ||--o{ attendances : "checks into"
    members ||--o{ feedbacks : "submits"
    members ||--o{ inquiries : "sends"
    members ||--o{ payment_transactions : "pays"
    members ||--o{ plan_purchases : "owns"
    class_schedules ||--o{ attendances : "records"
    payment_transactions ||--o{ plan_purchases : "funds"
```

The `admins` table stores administrator profiles linked by email to `accounts`.

## Schema conventions

All 16 tables are configured in `src/FitnessHome.Infrastructure/Persistence/Configurations/EntityConfigurations.cs`:

- **Naming:** Tables and columns use `snake_case` and avoid reserved SQL keywords. Keys and indexes use explicit `PK_`, `FK_`, `UX_`, `IX_`, and `CK_` prefixes.
- **Check constraints:** `class_schedules` enforces `end_time > start_time` and `group_number >= 1`.
- **Filtered unique indexes:** `admins.nic`, `trainers.nic`, and `members.nic` use `nic IS NOT NULL` filters so optional NIC values never collide on `NULL`.
- **Lookup and security indexes:** `user_sessions` indexes `(account_id, revoked_utc)`, `members` indexes `plan_expiry`, `inquiries` indexes `(recipient_role, status, submitted_utc)`, and `payment_transactions` indexes `(transaction_date, status)` for SARGable monthly revenue queries.
- **Optimistic concurrency:** `admins`, `trainers`, `members`, and `member_assessments` carry `row_version` columns mapped to native SQL Server `rowversion` and SQLite concurrency tokens during tests.

## Opt-in SQLite Demo / Portable mode

FitnessHome keeps **SQL Server Express (`.\SQLEXPRESS`)** as its production default and never silently falls back from SQL Server to SQLite. When explicitly opted in (`Database:Provider = "Sqlite"` via `appsettings.Demo.json`, the `FitnessHome (SQLite)` VS profile, or the `FitnessHome-Demo-Setup-win-x64.exe` / `FitnessHome-Demo-Portable-win-x64.zip` release):

- `ConnectionStringProvider` builds a SQLite connection string pointing to `%LocalAppData%\FitnessHome\fitnesshome.demo.db` (creating the parent directory automatically and enabling `Foreign Keys=True`).
- `DatabaseInitializer` checks schema existence directly against `sqlite_master` (`accounts` table) and calls `EnsureCreatedAsync()` instead of EF Core SQL Server migrations.
- **Documented differences vs. SQL Server:** EF migrations remain SQL Server-only, `GroupAllocator` skips `sp_getapplock`, and `row_version` columns use concurrency tokens rather than SQL Server auto-generated `rowversion` values.

## Automatic empty-database initialization

At startup, `DatabaseInitializer.CheckHealthAsync()` inspects connectivity and whether the schema is empty (`IsEmpty` — via `GetAppliedMigrationsAsync()` on SQL Server and `sqlite_master` on SQLite) plus `GetPendingMigrationsAsync()` on SQL Server. In `Demo` and `Development` modes (`AutoMigrate: true`, `SeedDemoData: true`), `Splash` automatically initializes the schema and seeds demo data when missing, empty, or behind on migrations. In `Production` mode, both flags default to `false`.

## Creating new migrations

Never edit an existing migration under `src/FitnessHome.Infrastructure/Persistence/Migrations/`. Add a new migration and regenerate `deploy/Generated-Schema.sql`:

```powershell
dotnet ef migrations add <MigrationName> `
  --project src/FitnessHome.Infrastructure `
  --startup-project src/FitnessHome.Infrastructure `
  --output-dir Persistence/Migrations

dotnet ef migrations script --idempotent `
  --project src/FitnessHome.Infrastructure `
  --startup-project src/FitnessHome.Infrastructure `
  --output deploy/Generated-Schema.sql
```

`DesignTimeDbContextFactory` defaults to Windows Auth on `.\SQLEXPRESS`. Set `FITNESSHOME_DESIGNTIME_CONNECTION` to target Docker SQL Server or another instance. See [Docker SQL Server](/guides/docker-sql-server/).
