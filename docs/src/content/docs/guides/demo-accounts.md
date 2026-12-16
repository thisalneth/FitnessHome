---
title: Demo accounts and test cards
description: Seeded Development credentials and simulated Visa and MasterCard test cards for local testing.
---

When `DOTNET_ENVIRONMENT=Demo` (SQLite) or `DOTNET_ENVIRONMENT=Development` (SQL Server / Docker) is active, `DatabaseSeeder.SeedDemoDataAsync` creates three demo accounts idempotently so you can inspect every workspace immediately.

To reset SQLite Demo data at any time, close the app and delete the local database file:

```powershell
Remove-Item "$env:LocalAppData\FitnessHome\fitnesshome.demo.db" -ErrorAction SilentlyContinue
```

## Development demo accounts

| Role | Display name | Email | Password |
| --- | --- | --- | --- |
| Administrator | `FitnessHome Admin` (`A001`) | `admin@fitnesshome.local` | `Admin@2026!Demo` |
| Trainer | `FitnessHome Trainer` (`T001`) | `trainer@fitnesshome.local` | `Trainer@2026!Demo` |
| Member | `FitnessHome Member` (`M001`) | `member@fitnesshome.local` | `Member@2026!Demo` |

These accounts are created only when development demo seeding runs. Never reuse demo passwords in a real gym installation.

## Simulated payment cards

When `Payments:EnableSimulatedCards` is `true` (default in local builds, disabled automatically by `deploy/Setup-SqlExpress.ps1` in production), `SimulatedPaymentGateway` validates Luhn checksums, brand prefixes (`4` for Visa, `51-55` or `2221-2720` for MasterCard), and future expiry dates without ever logging or persisting card numbers or CVC codes.

| Brand | Card holder | Card number | CVC | Expiry |
| --- | --- | --- | --- | --- |
| Visa | `John McClane` | `4532-0151-1283-0366` | `988` | `07` / `29` |
| MasterCard | `John McClane` | `5425-2334-3010-9903` | `888` | `07` / `29` |
| Visa | `Holly Gennero` | `4111-1111-1111-1111` | `198` | `07` / `29` |
| MasterCard | `FitnessHome Admin` | `5555-5555-5555-4444` | `777` | `07` / `29` |

### Fill a demo card in one click

Both the registration payment screen and the member renewal payment tab show a **Use a demo card** link below the card fields whenever `Payments:EnableSimulatedCards` is `true`. Click it and pick any of the four cards above to select the matching Visa or MasterCard option and populate the holder name, formatted card number, expiry, and CVC at once. When `Payments:EnableSimulatedCards` is `false`, `IDemoCardCatalog` returns an empty list and the link stays hidden.

Selecting **Cash** records a `Pending` transaction and activates the membership right away. An Administrator can then reconcile cash receipts to `Success` under **Admin -> Payments**.
