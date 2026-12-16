---
title: Security model
description: Argon2id password hashing, login lockout, timing-safe auth, DPAPI sessions, and least-privilege SQL Server Express access.
---

FitnessHome is hardened for shared gym front-desk Windows PCs with zero plaintext credentials stored in source control or install directories.

## Authentication and password hashing

- **Argon2id primary hasher:** `Argon2PasswordHasher` (`Isopoh.Cryptography.Argon2`) hashes passwords with RFC 9106 Argon2id (`19 MiB` memory cost, 3 iterations, 1 lane, 16-byte CSPRNG salt, 32-byte hash) using RAM-locked `SecureArray` buffers and explicit `CryptographicOperations.ZeroMemory` cleanup.
- **Transparent PBKDF2-SHA512 migration:** Existing `PBKDF2$SHA512$...` hashes verify cleanly and return `PasswordVerificationStatus.SuccessRehashNeeded`, prompting `AuthService` to rehash to Argon2id automatically on the user's next login.
- **Timing-safe anti-enumeration:** Unknown emails run a dummy Argon2id verification so response timing matches valid accounts, and login failures return generic messages.
- **Account lockout and deactivation:** Five consecutive wrong passwords lock the account for 15 minutes (`AccountLocked`). Administrators can deactivate any Member or Trainer account, immediately revoking all active `user_sessions`.

## Session and database secret protection

- **Revocable DPAPI sessions:** Remembered logins never write passwords to disk. `AuthService` stores the SHA-256 hash of a 32-byte random token in `user_sessions` and encrypts the raw token with Windows DPAPI (`DataProtectionScope.CurrentUser`) at `%LocalAppData%\FitnessHome\session.dat`.
- **Windows Authentication by default:** `ConnectionStringProvider` defaults to `Provider=SqlServer` and `IntegratedSecurity = true`. Staff Windows accounts placed in `FitnessHomeUsers` receive only `db_datareader` and `db_datawriter` on `[fitness-home]`. SQLite is strictly an explicit opt-in Demo/Portable mode with no silent fallback.
- **Optional SQL Auth fallback:** When a kiosk workstation uses SQL Authentication, `ConnectionStringProvider` decrypts credentials from `%ProgramData%\FitnessHome\db-credentials.dat` (DPAPI `LocalMachine`, ACL-restricted to `Administrators` and `FitnessHomeUsers`) and caches the resolved string in memory with `ZeroMemory` cleanup. For local Docker development, pass `--credentials-path` to store `fitnesshome_app` credentials in `%LocalAppData%\FitnessHome\db-credentials.dev.dat` without requiring administrator rights. See [Docker SQL Server](/guides/docker-sql-server/).

## Backups and restore hardening

- **Role enforcement in service layer:** Every mutating operation in `BackupService` (`CreateBackupAsync`, `RestoreBackupAsync`, `ExportBackupAsync`, `DeleteBackupAsync`) enforces `UserRole.Administrator` in addition to UI gating.
- **Archive & path safety:** Extraction enforces strict Zip-Slip canonical path checks and an uncompressed size cap (`Backups:MaxArchiveSizeMb`, default `1024 MB`). Deletion only permits `.zip` archives strictly inside the active backup directory, and retention pruning only removes expired `<db>_*.zip` archives (preserving `pre-restore` safety backups and unrelated files).
- **Tamper detection & atomic writes:** Backups include `manifest.json` with a streaming **SHA-256** payload checksum and are written atomically via `.tmp` move. Restores refuse checksum mismatches and engine mismatches, require explicit confirmation, invalidate `IMemoryCache`, and prompt re-login.
- **Least privilege preserved:** `Setup-SqlExpress.ps1` keeps application logins at `db_datareader` + `db_datawriter` by default. Passing `-EnableInAppBackups` grants `db_backupoperator` only (never `sysadmin`).

## Supply chain and payment hygiene

- NuGet auditing runs on every build (`NuGetAuditMode = all`, `NuGetAuditLevel = moderate`), verified with zero vulnerable packages across all projects.
- Card numbers and CVC codes are never logged or written to the database. `deploy/Setup-SqlExpress.ps1` disables `Payments:EnableSimulatedCards` automatically on production workstations, which empties `IDemoCardCatalog` and hides the Development **Use a demo card** picker from both payment screens.
