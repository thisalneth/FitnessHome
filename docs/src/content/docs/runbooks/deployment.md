---
title: Production deployment
description: Provision a Windows workstation with SQL Server Express, least-privilege roles, and locked-down configuration.
---

This runbook covers deploying `FitnessHome.Desktop` on a Windows workstation running a local SQL Server Express instance.

## Prerequisites

1. **Windows 10 or 11 (x64)** or Windows Server.
2. **.NET 10 Desktop Runtime** (or `.NET 10 SDK 10.0.405`+ when publishing from source).
3. **SQL Server Express (2019 or later)** installed as `.\SQLEXPRESS` with Windows Authentication enabled.

## Automated provisioning

Open an elevated PowerShell prompt (**Run as Administrator**) in the repository root:

```powershell
# 1. Publish Release binaries
dotnet publish src\FitnessHome.Desktop\FitnessHome.Desktop.csproj -c Release -o "C:\Program Files\FitnessHome"

# 2. Provision SQL Server Express, apply migrations, create Admin and Trainer, and seed 6 plans
.\deploy\Setup-SqlExpress.ps1 -AppExePath "C:\Program Files\FitnessHome\FitnessHome.Desktop.exe"
```

### Provisioning variants

- **Staging or demo PC with sample data:** `.\deploy\Setup-SqlExpress.ps1 -SeedDemoData`
- **Multi-PC gym LAN / kiosk PC using SQL Authentication:**
  1. Enable **TCP/IP** on a fixed port (for example `1433`) in **SQL Server Configuration Manager** and allow that port through Windows Firewall on the host PC.
  2. Run `.\deploy\Setup-SqlExpress.ps1 -UseSqlAuth -AppExePath "C:\Program Files\FitnessHome\FitnessHome.Desktop.exe"` on the host PC.
  3. On each client workstation, set `Database:Server` (for example `192.168.1.50,1433`) and `Database:AuthMode: "Sql"` in `%ProgramData%\FitnessHome\appsettings.json`, then encrypt the least-privilege SQL login with `FitnessHome.Desktop.exe --configure-db`.

`Setup-SqlExpress.ps1` creates the local `FitnessHomeUsers` group, grants only `db_datareader` and `db_datawriter`, writes `%ProgramData%\FitnessHome\appsettings.json` with `EnableSimulatedCards: false` for production, and locks directory ACLs to `Administrators` and `FitnessHomeUsers`.

> **Pre-built installer:** You can also install **`FitnessHome-Production-Setup-win-x64.exe`** from GitHub Releases (framework-dependent `.NET 10`, installs to `C:\Program Files\FitnessHome`, preserves `appsettings.json` on upgrades, and bundles the full `deploy/` folder).
