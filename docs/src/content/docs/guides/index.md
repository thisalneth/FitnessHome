---
title: Documentation hub
description: Start here to run FitnessHome locally, explore every workspace feature, review the architecture, or deploy to a Windows gym workstation.
---

FitnessHome is a Windows desktop gym management application built on .NET 10, Windows Forms, Entity Framework Core 10, and SQL Server Express. Every guide in this site maps directly to the running application and test suite.

## Where to start

1. **Instant demo (zero setup):** Run the branded **`FitnessHome-Demo-Setup-win-x64.exe`** installer (no admin rights needed, creates Desktop & Start Menu shortcuts) or grab the portable **`FitnessHome-Demo-Portable-win-x64.zip`** from GitHub Releases — or launch the **`FitnessHome (SQLite)`** profile in Visual Studio.
2. **Running from source with SQL Server or Docker:** Follow the [Local development guide](/guides/local-development/) to switch between the three Visual Studio launch profiles (`FitnessHome (SQLite)`, `FitnessHome (SQL Server - Windows Auth)`, and `FitnessHome (SQL Server - Docker)`) — or read [Docker SQL Server](/guides/docker-sql-server/) for container setup.
3. **Exploring demo workspaces:** Check [Demo accounts and test cards](/guides/demo-accounts/) for the seeded **FitnessHome Member**, **FitnessHome Trainer**, and **FitnessHome Admin** logins, plus simulated Visa/MasterCard test numbers.
4. **Reviewing every implemented screen:** Browse the [Feature overview](/features/) for detailed guides covering Onboarding, Member, Trainer, and Administrator portals.
5. **Editing WinForms layouts in Visual Studio:** Read the [Visual Studio WinForms Designer guide](/guides/winforms-designer/) to understand our parameterless-constructor and design-time guard conventions.
6. **Deploying to a gym front desk:** Follow the [Production deployment runbook](/runbooks/deployment/) for Windows workstation provisioning (single-PC or multi-PC LAN), least-privilege SQL roles, and nightly verified backups.
