---
title: Changelog
description: Summary of notable improvements in the .NET 10 modernization of FitnessHome.
---

Key improvements in the .NET 10 modernization of FitnessHome:

## Highlights in this release cycle

- **Admin Backups & Restore + UI polish:** Added a production-ready **Backups** tab in the Administrator portal (`IBackupService` / `BackupService`) with SHA-256 `.zip` manifests, Zip-Slip protection, SQLite online hot backups with atomic rollback restore, SQL Server `CHECKSUM` backup/verify/restore support, optional `-EnableInAppBackups` least-privilege flag in `Setup-SqlExpress.ps1`, custom dark confirmation dialog, and comprehensive docs. Fixed broken nested-panel borders on borderless popup dialogs (`MessageDialogStyle`), resized/padded the portal shell logo across Admin/Member/Trainer areas, and switched portal shell header titles to bundled non-italic **Rajdhani Bold**.
- **Opt-in SQLite Demo / Portable mode & GitHub migration:** Added explicit `DatabaseProvider.Sqlite` mode (`appsettings.Demo.json`, `FitnessHome (SQLite)` VS profile, self-contained `FitnessHome-Demo-Setup-win-x64.exe` installer and `FitnessHome-Demo-Portable-win-x64.zip` archive) alongside the existing SQL Server Express default and Docker SQL Server dev setup. Migrated CI/CD, Releases, and Pages hosting from GitLab to GitHub Actions (`.github/workflows/ci.yml`, `docs.yml`, `release.yml`) with a landing-page Download menu.
- **Astro + Starlight documentation site (`docs/`):** Custom scroll-driven landing page with frosted-glass responsive navigation, 3D MacBook hero, complete feature guides with live desktop screenshots, Mermaid ERD, and automated GitHub Pages deployment.
- **Complete Administrator and Trainer portals:** Implemented `Admin/Tabs/Members`, `Trainers`, `Plans`, `Payments` (cash settlement), and `Inquiries`, plus `Trainer/Tabs/AddClass`, `Trainer/Tabs/Feedbacks`, `Member/Tabs/ContactUs` inquiries, and self-service staff profile editing.
- **Security hardening:** Upgraded password hashing to OWASP Argon2id (`Isopoh.Cryptography.Argon2` 2.0.0) with transparent PBKDF2-SHA512 legacy rehash, timing-safe anti-enumeration, 5-attempt account lockout, account deactivation with session revocation, and strict `CardValidator` / `ContactValidator` checks.
- **Visual Studio WinForms Designer parity:** Added parameterless Designer constructors, `[ActivatorUtilitiesConstructor]` DI attributes, and `DesignModeHelper` guards across every Form, UserControl, modal dialog, and custom component, verified automatically via reflection tests.
- **Unified John McClane placeholders and demo accounts:** Replaced all legacy personal placeholders and test cards with **John McClane**, and seeded development demo accounts as **FitnessHome Admin**, **FitnessHome Trainer**, and **FitnessHome Member**.
