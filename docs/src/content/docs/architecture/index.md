---
title: System architecture
description: Three-layer .NET 10 Clean Architecture, Generic Host DI, WinForms lifecycle primitives, and writable paths.
---

FitnessHome separates pure domain logic, EF Core 10 persistence, and WinForms UI into three distinct projects so every operational rule can be tested without launching a desktop window.

## System layers

```mermaid
flowchart TD
    Desktop["FitnessHome.Desktop (net10.0-windows / WinForms)"]
    Infra["FitnessHome.Infrastructure (net10.0 / EF Core 10, Argon2id, DPAPI, Serilog)"]
    Core["FitnessHome.Core (net10.0 / zero dependencies)"]
    Tests["FitnessHome.Tests (xUnit + SQLite in-memory + Designer gate)"]

    Desktop --> Core
    Desktop --> Infra
    Infra --> Core
    Tests --> Core
    Tests --> Infra
    Tests --> Desktop
```

- `src/FitnessHome.Core`: Holds all 16 domain entities, enums, immutable DTOs (`Dtos.cs`), service contracts (`IServices.cs`), typed exceptions, `FitnessMetricsCalculator`, `PasswordPolicy`, `MemberIdFormatter`, `CardValidator`, and `ContactValidator`. Zero NuGet package dependencies.
- `src/FitnessHome.Infrastructure`: Implements every `Core` contract using `FitnessHomeDbContext`, `IDbContextFactory`, EF Core 10 migrations, `IMemoryCache`, `Argon2PasswordHasher` (with `Pbkdf2PasswordHasher` legacy fallback), Windows DPAPI secret storage, and transactional services.
- `src/FitnessHome.Desktop`: Hosts the Generic Host composition root in `Program.cs`, `AppFontRegistry`, `DesignModeHelper`, `FormNavigator`, `UiErrorHandler`, `IRefreshableView`, onboarding forms, and Member, Trainer, and Administrator workspaces.

## WinForms lifecycle primitives

1. **`IFormNavigator` (`FormNavigator`):** Owns `FitnessHomeApplicationContext`. Updates `AppContext.MainForm` before closing previous forms so window transitions never terminate the message loop.
2. **`IRefreshableView`:** Gives every dashboard tab a `RefreshDataAsync(CancellationToken ct = default)` hook triggered by area forms with cancellation protection on rapid tab switches.
3. **`IUiErrorHandler` (`UiErrorHandler`):** Wraps `async void` event handlers via `ExecuteSafeAsync`, disables busy controls during writes, marshals cross-thread errors to the UI thread, and keeps recoverable exceptions from crashing the desktop app.
4. **`IDbContextFactory<FitnessHomeDbContext>`:** Every service creates short-lived `NoTracking` contexts inside `await using` blocks and opens fresh contexts inside `CreateExecutionStrategy().ExecuteAsync(...)` so transient SQL Server retries start from a clean change tracker.

## Logging and writable paths

| Path | Scope | Contents |
| --- | --- | --- |
| `appsettings.{Environment}.local.json` | Per developer (git-ignored) | Optional local override (for example switching `Development` to Docker SQL Server). Copied only in `Debug` builds. |
| `%ProgramData%\FitnessHome\appsettings.json` | Machine-wide | Administrator-owned production overrides. |
| `%ProgramData%\FitnessHome\db-credentials.dat` | Machine-wide | Optional DPAPI `LocalMachine` encrypted SQL credentials (restricted to `Administrators` + `FitnessHomeUsers`). |
| `%LocalAppData%\FitnessHome\fitnesshome.demo.db` | Per Windows user | Opt-in SQLite Demo/Portable database (created via `EnsureCreatedAsync()`; delete to reset). |
| `%LocalAppData%\FitnessHome\db-credentials.dev.dat` | Per Windows user | Optional DPAPI `LocalMachine` encrypted SQL credentials for local Docker development (no admin required). |
| `%LocalAppData%\FitnessHome\session.dat` | Per Windows user | DPAPI `CurrentUser` encrypted revocable login token. |
| `%LocalAppData%\FitnessHome\logs\fitnesshome-*.log` | Per Windows user | Daily rolling Serilog logs (14-day retention, 10 MB cap). |
