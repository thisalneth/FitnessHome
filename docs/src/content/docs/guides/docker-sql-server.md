---
title: Docker SQL Server
description: Run SQL Server 2022 in Docker Compose with standard naming, automatic empty-database initialization on startup, and easy switching with Windows Authentication.
---

FitnessHome keeps **Windows Authentication** against `.\SQLEXPRESS` as its repository default. When SQL Server Express is not installed locally (or you prefer a containerized database), you can run SQL Server 2022 in Docker Compose using SQL Authentication while leaving the defaults untouched.

## Why Docker uses SQL Authentication

- Microsoft only ships **Linux** container images for SQL Server (`mcr.microsoft.com/mssql/server`); Windows container images are deprecated.
- A standalone Linux SQL Server container cannot authenticate local Windows users via Integrated Security / SSPI without joining an Active Directory domain and configuring Kerberos.
- `FitnessHome.Desktop` is a `net10.0-windows` WinForms application, so the desktop client runs on the Windows host and connects over TCP to `127.0.0.1:1433`.

## Standard Docker configuration

All defaults live in `.env.example` and `compose.yaml`:

| Setting | Default value | Purpose |
| --- | --- | --- |
| Database name (`MSSQL_DB_NAME`) | `fitness-home` | Matches the repo-wide database name |
| App SQL login (`MSSQL_APP_USER`) | `fitnesshome_app` | Dedicated login granted `db_owner` on `[fitness-home]` for local dev migrations (never uses `sa` from the app) |
| Admin (`sa`) password (`MSSQL_SA_PASSWORD`) | `Fh_LocalAdmin!2026` | Used only by the SQL Server container and one-shot `sqlserver-init` |
| App password (`MSSQL_APP_PASSWORD`) | `Fh_LocalApp!2026` | Stored encrypted via Windows DPAPI for `FitnessHome.Desktop` |
| Port (`MSSQL_PORT`) | `1433` | Bound strictly to loopback (`127.0.0.1:1433`) |
| Edition (`MSSQL_PID`) | `Developer` | Free for local development |
| Dev credentials file | `%LocalAppData%\FitnessHome\db-credentials.dev.dat` | DPAPI `LocalMachine` encrypted; no admin rights required and separate from production `%ProgramData%\FitnessHome\db-credentials.dat` |

> **Security note:** Change the placeholder passwords in `.env` before running on shared machines. `.env`, `appsettings.*.local.json`, and `*.dat` are all ignored by `.gitignore`.

## One-time setup

1. **Copy the environment template** (`.env` is git-ignored):

   ```powershell
   Copy-Item .env.example .env
   ```

2. **Start SQL Server in Docker:**

   ```powershell
   docker compose up -d --wait
   ```

   This starts `fitnesshome-sqlserver` and runs the one-shot `fitnesshome-sqlserver-init` container (`docker/init-db.sh`), which creates the **empty** `[fitness-home]` database and the `fitnesshome_app` login. It does **not** run migrations or seed data — the application does that automatically on launch.

3. **Store DPAPI-encrypted SQL credentials** (one-time per Windows machine):

   ```powershell
   $credPath = "$env:LocalAppData\FitnessHome\db-credentials.dev.dat"
   $env:FITNESSHOME_SQL_USER = "fitnesshome_app"
   $env:FITNESSHOME_SQL_PASSWORD = "Fh_LocalApp!2026" # match MSSQL_APP_PASSWORD in .env
   dotnet run --project src/FitnessHome.Desktop -- --configure-db --credentials-path $credPath
   Remove-Item Env:\FITNESSHOME_SQL_USER, Env:\FITNESSHOME_SQL_PASSWORD
   ```

4. **Create `src/FitnessHome.Desktop/appsettings.Development.local.json`** (git-ignored, copied only in `Debug` builds):

   ```json
   {
     "Database": {
       "Server": "127.0.0.1,1433",
       "Database": "fitness-home",
       "AuthMode": "Sql",
       "CredentialsFilePath": "%LocalAppData%\\FitnessHome\\db-credentials.dev.dat"
     }
   }
   ```

5. **Run the application** via `.\scripts\run.cmd`, `dotnet run`, or Visual Studio **F5**:

   ```powershell
   .\scripts\run.cmd
   ```

## Automatic empty-database initialization

On startup, `Splash` calls `DatabaseInitializer.CheckHealthAsync()`, which checks:

- `CanConnect` — whether SQL Server is reachable
- `IsEmpty` — whether zero EF Core migrations have been applied (`GetAppliedMigrationsAsync()`)
- `PendingMigrations` — any migrations not yet applied (`GetPendingMigrationsAsync()`)

In `Development` mode (`appsettings.Development.json` sets `AutoMigrate: true` and `SeedDemoData: true`):

- If the database is unreachable, empty, or behind on migrations, `Splash` logs the reason, applies all EF Core 10 migrations (`MigrateAsync()`), and idempotently seeds the six membership plans, demo accounts, classes, feedback, and open inquiry (`SeedDemoDataAsync()`).
- On subsequent launches, `CheckHealthAsync()` reports `IsReady == true` and skips migrations immediately.

In `Production` mode (`appsettings.json`), `AutoMigrate` and `SeedDemoData` remain `false` for safety. Use `deploy\Setup-SqlExpress.ps1` or `FitnessHome.Desktop.exe --migrate` explicitly.

## Switching between Docker SQL Auth, Windows Auth, and SQLite

### Recommended: Visual Studio launch profiles

`src/FitnessHome.Desktop/Properties/launchSettings.json` ships three one-click profiles with **zero hardcoded credentials**. After completing steps 1–3 above once (so `%LocalAppData%\FitnessHome\db-credentials.dev.dat` exists), select:

- **`FitnessHome (SQL Server - Docker)`** — sets `FITNESSHOME_Database__*` environment variables targeting `127.0.0.1,1433` with `AuthMode=Sql` and points only to the DPAPI credentials file path.
- **`FitnessHome (SQL Server - Windows Auth)`** — explicitly switches back to `.\SQLEXPRESS` with Windows Auth.
- **`FitnessHome (SQLite)`** — runs completely standalone in Demo mode using `%LocalAppData%\FitnessHome\fitnesshome.demo.db`.

From the terminal, use `dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQL Server - Docker)"`.

### Configuration precedence

`Program.cs` loads settings in this order (later entries override earlier ones):

1. `appsettings.json` (`.\SQLEXPRESS`, `AuthMode: "Windows"` — default)
2. `appsettings.{Environment}.json` (`Development` enables `AutoMigrate` and `SeedDemoData`; `Demo` enables SQLite)
3. `appsettings.{Environment}.local.json` (optional, git-ignored per-developer override)
4. `%ProgramData%\FitnessHome\appsettings.json` (production workstation override; skipped automatically in `Demo` / `Sqlite` mode)
5. `FITNESSHOME_*` environment variables (used by the Visual Studio profiles)

> **Custom Docker port note:** Because `FITNESSHOME_*` environment variables override `appsettings.Development.local.json`, if you run Docker on a non-default port (for example `14330`), pass `FITNESSHOME_Database__Server=127.0.0.1,14330` or launch via `.\scripts\run.cmd` with `appsettings.Development.local.json`.

### Switch back to Windows Authentication (`.\SQLEXPRESS`)

Remove or rename `src/FitnessHome.Desktop/appsettings.Development.local.json`:

```powershell
Remove-Item src/FitnessHome.Desktop/appsettings.Development.local.json
```

The next launch immediately reverts to `.\SQLEXPRESS` with Windows Authentication. Your Docker volume (`sqlserver-data`) and `.env` remain intact.

### Temporary one-off override via environment variables

Without editing any JSON file, you can override the target for a single terminal session:

```powershell
# Use Docker SQL Server for this session
$env:DOTNET_ENVIRONMENT = "Development"
$env:FITNESSHOME_Database__Server = "127.0.0.1,1433"
$env:FITNESSHOME_Database__AuthMode = "Sql"
$env:FITNESSHOME_Database__CredentialsFilePath = "$env:LocalAppData\FitnessHome\db-credentials.dev.dat"
dotnet run --project src/FitnessHome.Desktop
```

Clear those variables (or open a new terminal) to return to the configured default.

## EF Core migrations with Docker

`DesignTimeDbContextFactory` defaults to Windows Auth on `.\SQLEXPRESS`, and honors `FITNESSHOME_DESIGNTIME_CONNECTION` when you want to run `dotnet ef` against Docker:

```powershell
$env:FITNESSHOME_DESIGNTIME_CONNECTION = "Server=127.0.0.1,1433;Database=fitness-home;User Id=fitnesshome_app;Password=<your-app-password>;Encrypt=True;TrustServerCertificate=True;"
dotnet ef database update --project src/FitnessHome.Infrastructure --startup-project src/FitnessHome.Infrastructure
Remove-Item Env:\FITNESSHOME_DESIGNTIME_CONNECTION
```

## Stopping, resetting, and troubleshooting

- **Stop container (keep data):**
  ```powershell
  docker compose down
  ```
- **Reset database completely (deletes volume):**
  ```powershell
  docker compose down -v
  docker compose up -d --wait
  ```
  Launch the app again in `Development` mode to recreate all 16 tables and demo data automatically.
- **Check container status and logs:**
  ```powershell
  docker compose ps
  docker compose logs sqlserver-init
  ```
- **Verify `Release` builds stay clean:** `FitnessHome.Desktop.csproj` only copies `appsettings.Development.local.json` during `Debug` builds, so `Release` outputs never include your local override.
