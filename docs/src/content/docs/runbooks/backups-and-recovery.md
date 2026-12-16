---
title: Backups and disaster recovery
description: In-app Admin Backups & Restore plus nightly CHECKSUM-verified SQL Server Express backups and restore drills.
---

FitnessHome supports **two complementary backup workflows**: in-app management via **Admin → Backups**, and unattended nightly Windows Scheduled Tasks via `deploy/`.

## In-app Admin Backups & Restore

Administrators can open **Backups** from the Admin sidebar to create, verify, import, export, delete, and restore backups without leaving the app.

### Supported modes & permissions

| Mode | Backup | Restore | Notes |
| --- | --- | --- | --- |
| **SQLite (Demo/Portable)** | Yes (online `BackupDatabase` API + `PRAGMA integrity_check`) | Yes (atomic swap with `.rollback` recovery) | Stored by default at `%LocalAppData%\FitnessHome\backups`. Zero extra setup. |
| **Local SQL Server Express** | Requires `db_backupoperator` | Requires `sysadmin` or `dbcreator` | Stored by default at `%ProgramData%\FitnessHome\backups`. Pass `-EnableInAppBackups` to `Setup-SqlExpress.ps1` to grant `db_backupoperator` and backup folder ACLs without widening normal app permissions. |
| **Remote / Docker SQL Server** | Run on DB host | Run on DB host | SQL Server `BACKUP`/`RESTORE` reads and writes the **server host disk**; the UI displays an explicit notice and recommends running `deploy/Backup-Database.ps1` on the host. |

### Archive format

Every in-app backup is written atomically (`*.tmp` → `*.zip`) as `<database>_<yyyyMMdd_HHmmss>_<provider>.zip` containing:

- Database payload (`<database>.db` for SQLite or `<database>_<timestamp>.bak` for SQL Server)
- `manifest.json` with `formatVersion`, `provider`, `databaseName`, `createdUtc`, `createdBy`, `machineName`, `payloadFileName`, `payloadSizeBytes`, `payloadSha256`, `notes`, and `appVersion`

Legacy archives created by `deploy/Backup-Database.ps1` (containing a `.bak` without `manifest.json`) are recognized in the UI as **Legacy** archives and can still be verified and restored on SQL Server Express.

### Safe restore behavior

1. Extracts to an isolated temporary directory with **Zip-Slip path traversal** protection and an uncompressed size safety limit (`Backups:MaxArchiveSizeMb`, default `1024 MB`).
2. Validates `SHA-256` checksum, engine match (`Sqlite` vs `SqlServer`), and database integrity (`PRAGMA integrity_check` + required tables for SQLite; `RESTORE VERIFYONLY ... WITH CHECKSUM` for SQL Server).
3. Shows a confirmation dialog and optionally captures an automatic **pre-restore safety backup** (`*_pre-restore_*.zip`, excluded from retention pruning).
4. Applies the restore (atomic `.rollback` swap on SQLite; `SINGLE_USER WITH ROLLBACK IMMEDIATE` + `RESTORE DATABASE ... WITH REPLACE, CHECKSUM` + guaranteed `MULTI_USER` recovery in `finally` on SQL Server).
5. Invalidates `IMemoryCache`, runs `IDatabaseInitializer.CheckHealthAsync()`, writes an audit log entry via Serilog, and prompts the Administrator to **sign in again** so restored accounts and sessions load cleanly.

### Optional `appsettings.json` settings

```json
"Backups": {
  "Directory": "",
  "RetentionDays": 30,
  "MaxArchiveSizeMb": 1024
}
```

## Headless nightly backup and schedule

SQL Server Express does not ship with SQL Server Agent or native compressed backups. FitnessHome includes verified PowerShell backup scripts under `deploy/`.

```powershell
# Run an immediate verified backup
.\deploy\Backup-Database.ps1 -RetentionDays 30

# Register a nightly 02:00 AM Windows Scheduled Task under SYSTEM
.\deploy\Register-BackupTask.ps1 -AtTime "02:00" -RetentionDays 30 -OffsiteCopyPath "D:\OffsiteBackups\FitnessHome"
```

`Backup-Database.ps1` runs `BACKUP DATABASE ... WITH INIT, CHECKSUM`, validates the archive with `RESTORE VERIFYONLY ... WITH CHECKSUM`, compresses to `.zip`, deletes the uncompressed `.bak`, prunes archives older than `RetentionDays`, and logs results to `C:\ProgramData\FitnessHome\logs\backup.log`.

## Restore drill

Run a periodic restore check into a temporary verification database:

```powershell
Expand-Archive -Path "C:\ProgramData\FitnessHome\backups\fitness-home_YYYYMMDD_HHmmss.zip" -DestinationPath "C:\Temp\RestoreTest"

sqlcmd -S .\SQLEXPRESS -E -Q "RESTORE DATABASE [fitness-home-verify] FROM DISK = N'C:\Temp\RestoreTest\fitness-home_YYYYMMDD_HHmmss.bak' WITH MOVE N'fitness-home' TO N'C:\Temp\RestoreTest\fh.mdf', MOVE N'fitness-home_log' TO N'C:\Temp\RestoreTest\fh_log.ldf', RECOVERY;"
```

Drop `[fitness-home-verify]` once you confirm the tables and row counts look right.
