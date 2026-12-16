# Deployment toolkit

This folder contains the Windows and SQL Server Express provisioning, backup, and schema scripts for FitnessHome. For step-by-step installation, security hardening, and restore drills, read the [Production deployment runbook](../docs/src/content/docs/runbooks/deployment.md).

> These scripts provision production workstations. For local development, use the launchers in [`scripts/`](../scripts) instead (`run`, `build`, `test`, `verify`, and `setup`).

## Files in this folder

| File | Purpose |
| --- | --- |
| `Setup-SqlExpress.ps1` | Starts SQL Server Express, creates `[fitness-home]` with `SIMPLE` recovery, applies EF Core migrations, grants least-privilege `FitnessHomeUsers` access, bootstraps initial accounts, and locks down `%ProgramData%\FitnessHome\appsettings.json`. |
| `Backup-Database.ps1` | Runs `BACKUP DATABASE ... WITH CHECKSUM`, verifies integrity with `RESTORE VERIFYONLY`, compresses to `.zip`, prunes old archives, and optionally copies to an off-site folder. |
| `Register-BackupTask.ps1` | Registers a nightly `SYSTEM` Windows Scheduled Task that runs `Backup-Database.ps1`. |
| `Generated-Schema.sql` | Idempotent T-SQL schema generated from EF Core 10 migrations for audits or manual DBA review. |
