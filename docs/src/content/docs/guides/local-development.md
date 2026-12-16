---
title: Local development
description: Set up .NET 10, SQL Server Express, bundled UI fonts, and automated xUnit tests on Windows.
---

This guide walks through running FitnessHome on a Windows development machine and verifying both the desktop client and the automated test suite.

## Prerequisites

1. **Windows 10 or 11 (x64):** Required for Windows Forms (`net10.0-windows`) and Windows DPAPI.
2. **.NET 10 SDK (`10.0.405` or later `10.0.x`):** Pinned in `global.json` with `rollForward: latestFeature`.
3. **Database (choose one):**
   - **None (Instant Demo):** Select the **`FitnessHome (SQLite)`** launch profile — no database installation required.
   - **SQL Server Express (2019 or later):** Local `.\SQLEXPRESS` with Windows Authentication (production default).
   - **Docker Desktop:** Run SQL Server 2022 in Docker Compose — see the [Docker SQL Server guide](/guides/docker-sql-server/).
4. **Visual Studio 2026 (or Visual Studio 2022 17.14+):** With the **.NET desktop development** workload for WinForms Designer work.
5. **Node.js 22+ (optional):** Only needed when previewing or building the Astro + Starlight documentation site under `docs/`.

## Bundled UI fonts

FitnessHome loads `Noto Sans`, `Rajdhani`, and `Roboto` automatically at runtime from `src/FitnessHome.Desktop/Resources/fonts/` through `AppFontRegistry`. If you edit layouts in Visual Studio WinForms Designer, install those `.ttf` files into Windows so the designer renders the exact same font metrics.

## Switching databases with Visual Studio profiles

`src/FitnessHome.Desktop/Properties/launchSettings.json` ships three one-click profiles with **zero hardcoded credentials**. Selecting a profile is the recommended way to switch databases during development:

| Visual Studio profile | Database & Auth | Best for |
| --- | --- | --- |
| `FitnessHome (SQLite)` | Opt-in SQLite at `%LocalAppData%\FitnessHome\fitnesshome.demo.db` (`DOTNET_ENVIRONMENT=Demo`) | Zero-setup demos and quick UI walkthroughs (no SQL Server required) |
| `FitnessHome (SQL Server - Windows Auth)` | `.\SQLEXPRESS` with Windows Auth (`DOTNET_ENVIRONMENT=Development`) | Local dev against native SQL Server Express |
| `FitnessHome (SQL Server - Docker)` | `127.0.0.1,1433` with SQL Auth via DPAPI file `%LocalAppData%\FitnessHome\db-credentials.dev.dat` | Testing `sp_getapplock`, `rowversion`, EF migrations, and SQL Auth in Docker |

You can pass the exact same profile names on the command line via `dotnet run --project src/FitnessHome.Desktop --launch-profile "<profile name>"`.

## Quick start with the scripts

After cloning, double-click `scripts\run.cmd` (or run `.\scripts\run.ps1 -Demo` for SQLite mode) from the repository root. The [README](https://github.com/thisalneth/fitnesshome#quick-start) lists copy-paste demo logins and every script.

| Script | What it does |
| --- | --- |
| `scripts\run` | Checks prerequisites, builds once, and starts the app (pass `-Demo` for SQLite) |
| `scripts\build` | Restores and builds (`-Configuration Release` or `-Both`) |
| `scripts\test` | Runs the xUnit suite (`-Filter` for a subset) |
| `scripts\verify` | Package audit, Debug build with zero warnings, Release build, and tests |
| `scripts\publish-demo` | Publishes the self-contained `win-x64` SQLite Demo package and creates a zip |
| `scripts\setup` | Migrates and seeds the SQL Server database without opening the UI |
| `scripts\reset-database` | Drops `[fitness-home]` after a typed confirmation (`-Reseed` rebuilds it) |
| `scripts\audit-packages` | Fails on any known vulnerable NuGet package |
| `scripts\docs` | Previews or builds this documentation site |

Each script has a `.cmd` launcher for double-clicking and a `.ps1` file for the terminal.

## Build, test, and run by hand

These are the raw commands the scripts run:

```powershell
git clone https://github.com/thisalneth/fitnesshome.git
cd fitnesshome
dotnet restore FitnessHome.slnx
dotnet build FitnessHome.slnx -c Debug
dotnet test FitnessHome.slnx
# Zero-setup SQLite Demo mode:
dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQLite)"
# Or SQL Server Development mode (Windows Auth):
dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQL Server - Windows Auth)"
```

In `Demo` mode, `appsettings.Demo.json` selects `Database:Provider = "Sqlite"` with `AutoMigrate: true` and `SeedDemoData: true`, creating `%LocalAppData%\FitnessHome\fitnesshome.demo.db` via `EnsureCreatedAsync()`. In `Development` mode, `appsettings.Development.json` targets SQL Server Express (or Docker) and applies EF Core 10 migrations automatically.

To run against **Docker SQL Server** instead of `.\SQLEXPRESS`, follow the [Docker SQL Server guide](/guides/docker-sql-server/) and pick the **`FitnessHome (SQL Server - Docker)`** Visual Studio profile. `appsettings.Development.local.json` remains supported as an optional override (for example, if you run Docker on a custom port).

## Previewing the documentation site locally

```powershell
npm --prefix docs ci
npm --prefix docs run dev
```

Open `http://localhost:4321/` in your browser to preview both the scroll-driven landing page and Starlight docs.
