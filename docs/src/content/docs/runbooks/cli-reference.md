---
title: Headless CLI reference
description: Administrative command-line flags and environment variables supported by FitnessHome.Desktop.exe.
---

`FitnessHome.Desktop.exe` supports headless maintenance commands for automated provisioning and DBA operations. Never pass passwords as command-line arguments. Provide them through `FITNESSHOME_*` environment variables or interactive masked prompts.

## Supported flags

| Flag | Purpose |
| --- | --- |
| `--configure-db` | Encrypts and saves SQL Authentication credentials with Windows DPAPI (`FITNESSHOME_SQL_USER` and `FITNESSHOME_SQL_PASSWORD`, or prompt). Supports optional `--credentials-path <file>` to override the default `%ProgramData%\FitnessHome\db-credentials.dat` (used for local Docker dev). |
| `--migrate` | Applies all pending EF Core 10 migrations on SQL Server, or runs `EnsureCreatedAsync()` when `Database:Provider` is `Sqlite`. |
| `--bootstrap-admin` | Creates the initial Administrator account (`FITNESSHOME_ADMIN_PASSWORD` or masked prompt). |
| `--bootstrap-trainer` | Creates the initial Head Trainer account (`FITNESSHOME_TRAINER_PASSWORD` or masked prompt). |
| `--seed-plans` | Seeds the six default membership tiers and benefits idempotently. |
| `--seed-demo` | Seeds development demo accounts (`FitnessHome Admin`, `FitnessHome Trainer`, and `FitnessHome Member`), plans, assessment history, sample classes, feedback, and an open inquiry. |

## Configuration precedence

`Program.cs` loads settings in this order (later entries override earlier ones):

1. `appsettings.json` beside `FitnessHome.Desktop.exe`
2. `appsettings.{Environment}.json`
3. `appsettings.{Environment}.local.json` (optional, git-ignored per-developer override)
4. `%ProgramData%\FitnessHome\appsettings.json` (skipped automatically when `DOTNET_ENVIRONMENT=Demo` or `Database:Provider=Sqlite` in app-local config)
5. `FITNESSHOME_*` environment variables
