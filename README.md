<div align="center">

  <img src="docs/images/banner.png" alt="Fitness Home banner" width="100%" />

  <h1>Fitness Home</h1>

  <p>
    Windows desktop gym management application built on .NET 10, Windows Forms, EF Core 10, and SQL Server Express (with opt-in portable SQLite Demo mode).
  </p>

  <p>
    <a href="https://github.com/thisalneth/fitnesshome/releases/latest">
      <img src="https://img.shields.io/github/v/release/thisalneth/fitnesshome?style=for-the-badge&logo=github&logoColor=white&color=A1D200" alt="Release" />
    </a>
    <a href="https://github.com/thisalneth/fitnesshome/actions/workflows/ci.yml">
      <img src="https://img.shields.io/github/actions/workflow/status/thisalneth/fitnesshome/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI&color=0D0D0D" alt="CI status" />
    </a>
    <a href="https://github.com/thisalneth/fitnesshome/commits/main">
      <img src="https://img.shields.io/github/last-commit/thisalneth/fitnesshome?style=for-the-badge&logo=git&logoColor=white&color=0D0D0D" alt="Last commit" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/github/license/thisalneth/fitnesshome?style=for-the-badge&color=0D0D0D" alt="License" />
    </a>
  </p>

  <p>
    <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
    <img src="https://img.shields.io/badge/C%23-13-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" />
    <img src="https://img.shields.io/badge/Windows_Forms-Desktop-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows Forms" />
    <img src="https://img.shields.io/badge/EF_Core-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="EF Core 10" />
    <img src="https://img.shields.io/badge/SQL_Server-Express-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" alt="SQL Server Express" />
    <img src="https://img.shields.io/badge/SQLite-Portable_Demo-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite Demo" />
    <img src="https://img.shields.io/badge/Argon2id-OWASP-0D0D0D?style=for-the-badge" alt="Argon2id" />
    <img src="https://img.shields.io/badge/xUnit-57_Tests-512BD4?style=for-the-badge" alt="57 xUnit Tests" />
  </p>

  <h4>
    <a href="https://fitnesshome.nethmina.me/" target="_blank">Live docs</a>
    <span> · </span>
    <a href="https://github.com/thisalneth/fitnesshome/releases/latest/download/FitnessHome-Demo-Setup-win-x64.exe">Download Demo Installer (Windows)</a>
    <span> · </span>
    <a href="#quick-start">Quick start</a>
    <span> · </span>
    <a href="#screenshots">Screenshots</a>
    <span> · </span>
    <a href="#architecture">Architecture</a>
  </h4>

</div>

## Table of Contents

- [Overview](#overview)
- [Quick Start](#quick-start)
  - [Option 1 — Instant Demo (Zero Setup)](#option-1--instant-demo-zero-setup)
  - [Option 2 — Run from Source (Visual Studio & CLI)](#option-2--run-from-source-visual-studio--cli)
  - [Database Modes Comparison](#database-modes-comparison)
  - [Demo Logins & Simulated Cards](#demo-logins--simulated-cards)
- [Screenshots](#screenshots)
- [Architecture](#architecture)
- [Engineering Highlights](#engineering-highlights)
- [Production Deployment & Developer Scripts](#production-deployment--developer-scripts)
- [Documentation](#documentation)
- [Brand Palette & Authors](#brand-palette--authors)

---

## Overview

Fitness Home runs the daily operations of a training facility from a single Windows desktop workstation, separating **Member**, **Trainer**, and **Administrator** workspaces across onboarding, 24-member training groups, class schedules, attendance check-ins, body composition assessments, and cash or card billing.

It began as a student project built by the **17th Batch of the Diploma in Information Technology** at **Esoft Metro Campus, Gampaha Branch**, under an academic constraint requiring **Windows Forms (`WinForms`)** with a **direct SQL Server connection and no separate HTTP API layer**. We modernized the codebase onto **.NET 10** and **EF Core 10** with strict layer isolation (`Core` / `Infrastructure` / `Desktop`), database-enforced concurrency (`Serializable` + `sp_getapplock` + `row_version`), OWASP **Argon2id** password hashing, and revocable **DPAPI** sessions.

---

## Quick Start

### Option 1 — Instant Demo (Zero Setup)

No .NET SDK, no SQL Server, and no Docker required (Windows 10/11 x64 only):

1. Download and run **[`FitnessHome-Demo-Setup-win-x64.exe`](https://github.com/thisalneth/fitnesshome/releases/latest/download/FitnessHome-Demo-Setup-win-x64.exe)** from [GitHub Releases](https://github.com/thisalneth/fitnesshome/releases/latest) *(branded dark Inno Setup installer — installs per-user with no admin prompt, creates Start Menu & optional Desktop shortcuts — or grab the portable [`FitnessHome-Demo-Portable-win-x64.zip`](https://github.com/thisalneth/fitnesshome/releases/latest/download/FitnessHome-Demo-Portable-win-x64.zip) if you prefer not to install)*.
2. Launch **FitnessHome Demo** from the installer finish screen, Start Menu, or Desktop shortcut.
   - *Unsigned build note:* If Windows SmartScreen appears once, click **More info → Run anyway**.
3. Sign in with any [demo account below](#demo-logins--simulated-cards).

The Demo package runs against an isolated local SQLite file at `%LocalAppData%\FitnessHome\fitnesshome.demo.db`, seeded automatically on first launch. To reset all demo data, close the app and delete that file:

```powershell
Remove-Item "$env:LocalAppData\FitnessHome\fitnesshome.demo.db" -ErrorAction SilentlyContinue
```

> **SQLite Demo vs. SQL Server Production:** Demo mode uses SQLite strictly as an opt-in portable sandbox (`EnsureCreatedAsync()`). There is **no silent fallback** from SQL Server to SQLite. In Demo mode, `sp_getapplock` is skipped and `row_version` columns act as concurrency tokens rather than SQL Server auto-generated `rowversion` values.

### Option 2 — Run from Source (Visual Studio & CLI)

**Prerequisites:** Windows 10/11 (x64), [.NET 10 SDK](https://dotnet.microsoft.com/download) (`10.0.405+`), and optionally Visual Studio 2026 (or 2022 17.14+), SQL Server Express, or Docker Desktop (only needed for the SQL Server profiles).

1. Clone the repository:

   ```powershell
   git clone https://github.com/thisalneth/fitnesshome.git
   cd fitnesshome
   ```

2. Open `FitnessHome.slnx` in Visual Studio and choose one of the three built-in launch profiles (no passwords are hardcoded in the repository):

   - **`FitnessHome (SQLite)`** — zero setup; creates and seeds `%LocalAppData%\FitnessHome\fitnesshome.demo.db`.
   - **`FitnessHome (SQL Server - Windows Auth)`** — connects to local `.\SQLEXPRESS` with Windows Authentication and auto-applies EF Core migrations.
   - **`FitnessHome (SQL Server - Docker)`** — connects to SQL Server 2022 in Docker (`127.0.0.1,1433`) using DPAPI-encrypted dev credentials at `%LocalAppData%\FitnessHome\db-credentials.dev.dat` (see the [Docker SQL Server guide](docs/src/content/docs/guides/docker-sql-server.md) for the one-time container setup).

3. Or run straight from PowerShell:

   ```powershell
   # Instant SQLite Demo mode (no database install required)
   .\scripts\run.ps1 -Demo

   # Default Development mode (.\SQLEXPRESS or Docker via appsettings.Development.local.json)
   .\scripts\run.cmd

   # Or pick any launch profile directly
   dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQLite)"
   ```

### Database Modes Comparison

| Mode | Database & Auth | How it's selected | Best for |
| --- | --- | --- | --- |
| **Demo Installer (.exe) / Portable ZIP** | SQLite (`%LocalAppData%\FitnessHome\fitnesshome.demo.db`) | `FitnessHome-Demo-Setup-win-x64.exe` or `FitnessHome-Demo-Portable-win-x64.zip` (`appsettings.Demo.json` mapped to `appsettings.json`) | Recruiters & zero-setup Windows evaluation |
| **VS / Dev — SQLite** | SQLite (`%LocalAppData%\FitnessHome\fitnesshome.demo.db`) | `FitnessHome (SQLite)` profile (`DOTNET_ENVIRONMENT=Demo`) | Quick UI walkthroughs from source |
| **VS / Dev — Docker** | SQL Server 2022 (`127.0.0.1,1433`), DPAPI SQL Auth | `FitnessHome (SQL Server - Docker)` profile | Testing `sp_getapplock`, `rowversion`, EF migrations, & SQL Auth |
| **VS / Dev — Native SQL** | `.\SQLEXPRESS`, Windows Auth | `FitnessHome (SQL Server - Windows Auth)` profile | Devs with local SQL Server Express |
| **Production (Single-PC)** | `.\SQLEXPRESS`, Windows Auth | Default `appsettings.json` (`AutoMigrate: false`, `SeedDemoData: false`) | Single front-desk workstation |
| **Production (Multi-PC LAN)** | SQL Server Express over TCP/IP fixed port, least-privilege SQL Auth | `%ProgramData%\FitnessHome\appsettings.json` + DPAPI `db-credentials.dat` | Multi-workstation gym LAN deployment |

### Demo Logins & Simulated Cards

Seeded automatically in both `Demo` (SQLite) and `Development` (SQL Server / Docker) modes:

| Role | Display name | Email | Password |
| --- | --- | --- | --- |
| Administrator | `FitnessHome Admin` (`A001`) | `admin@fitnesshome.local` | `Admin@2026!Demo` |
| Trainer | `FitnessHome Trainer` (`T001`) | `trainer@fitnesshome.local` | `Trainer@2026!Demo` |
| Member | `FitnessHome Member` (`M001`) | `member@fitnesshome.local` | `Member@2026!Demo` |

Click **Use a demo card** on the registration or renewal payment screen (or choose **Cash** to create a `Pending` transaction for admin settlement):

| Brand | Card holder | Card number | CVC | Expiry |
| --- | --- | --- | --- | --- |
| Visa | `John McClane` | `4532015112830366` | `988` | `07/29` |
| MasterCard | `John McClane` | `5425233430109903` | `888` | `07/29` |
| Visa | `Holly Gennero` | `4111111111111111` | `198` | `07/29` |
| MasterCard | `FitnessHome Admin` | `5555555555554444` | `777` | `07/29` |

---

## Screenshots

<div align="center">
  <img src="docs/images/trainer-assessments.png" alt="Trainer Assessments workspace showing Weight delta, Daily Calorie Goal, BMR, LBM, BFP, Activity Level, and body measurements" width="94%" />
  <p><em>Trainer Assessments workspace: live weight delta tracking, Mifflin-St Jeor BMR, Deurenberg BFP and LBM cards, and 5-tier activity selection.</em></p>
</div>

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/onboarding-login.png" alt="FitnessHome Login screen with Remember me and password visibility toggle" width="100%" />
      <p><strong>Sign-in & DPAPI session restore:</strong> Argon2id verification, timing-safe dummy checks, 5-attempt lockout, and revocable Remember me tokens.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/onboarding-register-payment.png" alt="Registration step 3 payment screen showing Visa card details and LKR breakdown" width="100%" />
      <p><strong>Atomic 3-step self-registration:</strong> Luhn validation, server-side LKR totals, and atomic Member, Account, Group, and Ledger persistence.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/member-membership.png" alt="Member Membership tab showing active Individual plan and adjacent Couple and Family tiers" width="100%" />
      <p><strong>Self-service membership renewals:</strong> Renew keeping remaining days or switch tiers with automatic 24-member group placement.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/trainer-add-class.png" alt="Trainer Add Class view with class name, 24-hour times, date, and group selector" width="100%" />
      <p><strong>Group class scheduling:</strong> Pick any plan and 24-member group (`1/24`) with automatic double-booking overlap protection.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/admin-dashboard.png" alt="Administrator Dashboard showing daily attendance, monthly revenue in LKR, active members, and facility schedule" width="100%" />
      <p><strong>Facility KPI dashboard:</strong> Unique daily check-ins, collected monthly revenue (`Success` only), active members, and facility schedule.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/admin-payments.png" alt="Administrator Payments tab showing transaction ledger and Settle Cash button" width="100%" />
      <p><strong>Payments & cash settlement:</strong> Paginated ledger (`Pending`, `Success`, `Failed`) with front-desk cash reconciliation.</p>
    </td>
  </tr>
</table>

<details>
<summary><strong>View 7 more screens (Member, Trainer, Admin, and Splash)</strong></summary>
<br />
<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/member-dashboard.png" alt="Member Dashboard" width="100%" />
      <p><strong>Member Dashboard:</strong> Daily schedule with live attendance badges, body composition cards, and active plan summary.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/member-contact-us.png" alt="Member Contact Us" width="100%" />
      <p><strong>Member Contact Us:</strong> Direct Trainer/Admin inquiries alongside coaching feedback.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/trainer-attendance.png" alt="Trainer Attendance" width="100%" />
      <p><strong>Trainer Attendance:</strong> Look up `M001` and mark daily attendance backed by a unique upsert constraint.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/trainer-feedbacks.png" alt="Trainer Feedbacks" width="100%" />
      <p><strong>Trainer Feedback & Inquiries:</strong> Review feedback cards and reply to or resolve inquiries inline.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/admin-members.png" alt="Admin Members directory" width="100%" />
      <p><strong>Admin Members directory:</strong> Searchable directory with inline edits, plan switching, account disablement, and password resets.</p>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/admin-plans.png" alt="Admin Membership Plans" width="100%" />
      <p><strong>Admin Plans & Benefits:</strong> Edit monthly LKR fees, lead trainers, and benefits with instant `IMemoryCache` invalidation.</p>
    </td>
  </tr>
  <tr>
    <td colspan="2" align="center">
      <img src="docs/images/splash-screen.jpg" alt="Fitness Home splash screen" width="70%" />
      <p><strong>Async Startup Splash:</strong> Provider-aware DB health checks, initialization, and DPAPI session restore without blocking the UI.</p>
    </td>
  </tr>
</table>
</details>

---

## Architecture

```mermaid
flowchart LR
    Desktop["FitnessHome.Desktop<br/>(WinForms + Generic Host DI)"]
    Infra["FitnessHome.Infrastructure<br/>(EF Core 10 + Argon2id + DPAPI)"]
    Core["FitnessHome.Core<br/>(Entities, Domain Math, Contracts)"]
    Sql[("SQL Server Express (default)<br/>or Opt-in SQLite Demo")]
    Tests["FitnessHome.Tests<br/>(57 xUnit + SQLite + Designer Tests)"]

    Desktop --> Core
    Desktop --> Infra
    Infra --> Core
    Infra --> Sql
    Tests --> Core
    Tests --> Infra
    Tests --> Desktop
```

| Path | Responsibility |
| --- | --- |
| `src/FitnessHome.Core/` | Dependency-free `net10.0` domain layer: 16 entities, enums (including `DatabaseProvider`), physiological math, validators, DTOs, contracts, and typed exceptions. |
| `src/FitnessHome.Infrastructure/` | EF Core 10 `FitnessHomeDbContext`, Fluent API configs, SQL Server migrations, opt-in SQLite support, `DatabaseSeeder`, Argon2id + legacy PBKDF2 rehash, DPAPI stores, and transactional services. |
| `src/FitnessHome.Desktop/` | `net10.0-windows` WinForms client: Generic Host DI root, `launchSettings.json` 3-profile switcher, `Demo-win-x64` / `Production-win-x64` publish profiles, onboarding, and Member, Trainer, and Admin portals. |
| `tests/FitnessHome.Tests/` | 57 xUnit tests: unit rules, relational SQLite integration tests, file-backed SQLite initialization tests, STA layout checks, and WinForms Designer reflection checks. |
| `deploy/` | PowerShell SQL Server Express provisioning (`Setup-SqlExpress.ps1`), nightly verified backups (`Backup-Database.ps1`), Scheduled Task registration, and `Generated-Schema.sql`. |
| `scripts/` | One-click `.cmd` / `.ps1` launchers (`run`, `build`, `test`, `verify`, `publish-demo`, `setup`, `audit-packages`, `reset-database`, `docs`, `install-hooks`). |
| `docs/` | Astro + Starlight docs site with Three.js 3D hero, package Download menu, Mermaid ERD, guides, and runbooks deployed to GitHub Pages. |
| `.github/workflows/` | GitHub Actions CI (`ci.yml`), GitHub Pages deploy (`docs.yml`), and automated Release packager (`release.yml`). |

---

## Engineering Highlights

- **Strict 3-layer isolation:** `FitnessHome.Core` has zero NuGet or UI dependencies; `FitnessHome.Infrastructure` owns all EF Core, SQL, and DPAPI code behind `Core` interfaces.
- **Short-lived `DbContext` + execution strategies:** Every operation uses `IDbContextFactory<FitnessHomeDbContext>` with `NoTracking` inside `await using`, wrapping multi-write workflows in `CreateExecutionStrategy().ExecuteAsync(...)`.
- **Atomic 24-member group packing:** `GroupAllocator` combines `Serializable` transactions with SQL Server `sp_getapplock` so concurrent sign-ups never overfill groups.
- **Shared-PC security:** RFC 9106 **Argon2id** (`19 MiB`, 3 iterations, `ZeroMemory` cleanup) with transparent PBKDF2-SHA512 rehash, timing-safe dummy checks, 5-attempt lockout, revocable SHA-256 **DPAPI** session tokens, and zero hardcoded passwords.
- **Physiological domain & audit trail:** Mifflin-St Jeor BMR, 5-tier TDEE, Deurenberg BFP, and LBM with immutable `member_assessment_history` snapshots.
- **Built-in Backups & Restore:** Admin **Backups** tab supports SHA-256 verified `.zip` archives with `manifest.json`, online SQLite hot backups + atomic rollback restore, SQL Server `CHECKSUM` backup/verify/restore, Zip-Slip protection, pre-restore safety backups, and retention pruning alongside headless `deploy/Backup-Database.ps1` scheduling.
- **GitHub Actions CI/CD:** Windows `.NET 10` verification (`-warnaserror`, NuGet vulnerability audit, xUnit tests, Demo publish smoke check), automated GitHub Pages deployment, and tag-driven Releases with `SHA256SUMS.txt`.

---

## Production Deployment & Developer Scripts

For real gym deployments, install **[`FitnessHome-Production-Setup-win-x64.exe`](https://github.com/thisalneth/fitnesshome/releases/latest/download/FitnessHome-Production-Setup-win-x64.exe)** (framework-dependent `.NET 10 Desktop Runtime`, installs to `C:\Program Files\FitnessHome`, preserves `appsettings.json` on upgrades, and includes `deploy/`) or publish from source, then follow the [Production deployment runbook](docs/src/content/docs/runbooks/deployment.md):

- **Single-PC:** Default `appsettings.json` (`.\SQLEXPRESS`, Windows Auth) + `.\deploy\Setup-SqlExpress.ps1`.
- **Multi-PC LAN:** Enable TCP/IP on a fixed port, configure `%ProgramData%\FitnessHome\appsettings.json` on each client with least-privilege SQL Auth via `--configure-db`.

| Script | Purpose | Command |
| --- | --- | --- |
| `run` | Build and launch (`-Demo` for SQLite, default for SQL Server / Docker) | `.\scripts\run.ps1 -Demo` |
| `build` | Restore and build (`-Configuration Release` or `-Both`) | `.\scripts\build.ps1 -Both` |
| `test` | Run the xUnit suite (`-Filter` for a subset) | `.\scripts\test.ps1` |
| `verify` | Full gate: NuGet audit, zero-warning Debug, Release, and tests | `.\scripts\verify.ps1` |
| `publish-demo` | Publish & zip the self-contained SQLite Demo portable archive | `.\scripts\publish-demo.ps1` |
| `build-installers` | Publish Demo & Production, build Inno Setup `.exe` installers, portable ZIP & `SHA256SUMS.txt` | `.\scripts\build-installers.ps1` |
| `setup` | Migrate and seed the SQL Server dev DB headlessly | `.\scripts\setup.ps1` |
| `audit-packages` | Fail on any known vulnerable NuGet package | `.\scripts\audit-packages.ps1` |
| `reset-database` | Drop local `[fitness-home]` after typed confirmation | `.\scripts\reset-database.ps1 -Reseed` |
| `docs` | Preview or build the Astro docs site (`-Build`) | `.\scripts\docs.ps1` |
| `install-hooks` | Install optional pre-push hook verifying `docs/` builds | `.\scripts\install-hooks.ps1` |

<details>
<summary><strong>Raw CLI commands & troubleshooting</strong></summary>

```powershell
dotnet restore FitnessHome.slnx
dotnet build FitnessHome.slnx -c Debug
dotnet build FitnessHome.slnx -c Release
dotnet test FitnessHome.slnx

# Launch any Visual Studio profile from CLI
dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQLite)"
dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQL Server - Windows Auth)"
dotnet run --project src/FitnessHome.Desktop --launch-profile "FitnessHome (SQL Server - Docker)"
```

Headless flags on `FitnessHome.Desktop.exe`: `--migrate`, `--seed-plans`, `--seed-demo`, `--bootstrap-admin`, `--bootstrap-trainer`, `--configure-db`.

- **`SQL Server Express service is Stopped`:** Run `Start-Service 'MSSQL$SQLEXPRESS'` in an elevated PowerShell (or use the `FitnessHome (SQLite)` profile / Docker).
- **5 failed logins locked account:** Wait 15 minutes, or reset local data (delete `%LocalAppData%\FitnessHome\fitnesshome.demo.db` for SQLite or run `.\scripts\reset-database.ps1 -Reseed` for SQL Server).
- **`running scripts is disabled`:** Use the `.cmd` launchers in `scripts/` (e.g., `.\scripts\run.cmd`).

</details>

---

## Documentation

Visit **[fitnesshome.nethmina.me](https://fitnesshome.nethmina.me/)** or browse the source guides:

- [Documentation hub](docs/src/content/docs/guides/index.md) · [Local development](docs/src/content/docs/guides/local-development.md) · [Docker SQL Server](docs/src/content/docs/guides/docker-sql-server.md) · [Demo accounts](docs/src/content/docs/guides/demo-accounts.md)
- [Feature overview](docs/src/content/docs/features/index.md) · [System architecture](docs/src/content/docs/architecture/index.md) · [Database & EF Core 10](docs/src/content/docs/architecture/database.md) · [Security model](docs/src/content/docs/architecture/security.md)
- [Production deployment](docs/src/content/docs/runbooks/deployment.md) · [Backups & recovery](docs/src/content/docs/runbooks/backups-and-recovery.md) · [Headless CLI reference](docs/src/content/docs/runbooks/cli-reference.md)

---

## Brand Palette & Authors

| Color | Hex |
| --- | --- |
| Background | `#0D0D0D` |
| Accent | `#A1D200` |
| Text | `#FFFFFF` |

- **Nethmina Gunasekara** (`nethminagunasekara01@gmail.com`)
- **Shanuka Ravishan** (`shanukaravishan01@gmail.com`)

Acknowledgments: [SVG Repo](https://www.svgrepo.com) for desktop UI icons, and [Awesome README Template by Louis3797](https://github.com/Louis3797/awesome-readme-template) for the original README layout inspiration.
