---
title: Fitness domain and group packing
description: Roles, ID prefixes, six membership tiers, 24-member training group allocation, and physiological equations.
---

FitnessHome models the daily rhythm of a real training facility, from member sign-up and group class capacity to body composition assessments and monthly revenue.

## Roles and ID formats

Every user signs in through the unified `accounts` table that maps to a role-specific profile. `MemberIdFormatter` formats numeric IDs consistently across dashboards and search bars:

| Role | Prefix | Example | Parser helper |
| --- | --- | --- | --- |
| Member | `M` | `M001` | `TryParseMemberId` |
| Trainer | `T` | `T001` | `TryParseTrainerId` |
| Administrator | `A` | `A001` | `TryParseAdminId` |

Parsers accept both prefixed IDs (`M001`, `m1`) and plain numbers (`1`) so coaches and front-desk staff can look up members quickly during peak hours.

## Membership plans and pricing

`DatabaseSeeder.SeedPlansAsync` seeds six default monthly tiers (priced in LKR) idempotently once at least one trainer exists:

| Plan | Monthly fee (LKR) | Highlights |
| --- | --- | --- |
| Basic | 3,500 | Cardio and weight floor, group classes, lockers, fitness assessment, standard diet plan, monthly progress report. |
| Individual | 4,500 | Cardio and weight floor, group classes, lockers, personalized assessment, diet plans, monthly progress report. |
| Couple | 7,800 | Access for 2 people, on-time supervision, personalized assessments for each member, diet plans, monthly progress report. |
| Premium | 8,900 | Individual benefits plus custom diet plans, sauna and steam room, towel service, priority group class booking. |
| Family | 11,500 | Access for 3 to 5 people, on-time supervision, individual assessments, diet plans, parking lot access. |
| VIP | 14,500 | Premium benefits plus personalized diet plans, unlimited guest passes, complimentary personal training session, supplement and gear discounts. |

`MembershipService.GetAllPlansAsync` caches the catalog in `IMemoryCache` (5-minute sliding, 30-minute absolute expiration) and invalidates automatically whenever an Administrator saves or deletes a plan.

## Training groups and 24-member capacity

`GroupAllocator` caps every training group at `24` members (`MaxMembersPerGroup = 24`) per membership plan.

When a member registers or switches to a different plan, `GroupAllocator.AssignMemberToGroupAsync` runs inside a `Serializable` transaction and acquires an exclusive SQL Server application lock (`sp_getapplock` on `FitnessHome_PlanGroup_{planId}`), verifying the integer lock return code. It scans existing groups in ascending order, fills the first group with fewer than 24 members, and opens a new group number only when all lower groups are full.

## Physiological assessments and formulas

Coaches record height (`HeightCm`), weight (`WeightKg`), training volume (`ActivityLevel`), and daily calorie goal (`CalorieGoal`) in `member_assessments` while appending every update to `member_assessment_history`.

### Mifflin-St Jeor BMR and TDEE

- Male BMR: `(10 * weightKg) + (6.25 * heightCm) - (5 * age) + 5`
- Female BMR: `(10 * weightKg) + (6.25 * heightCm) - (5 * age) - 161`
- TDEE: `BMR * activityMultiplier` (rounded away from zero to whole `kcal`)

| Activity level | Training frequency | Multiplier |
| --- | --- | --- |
| Sedentary | Little to no structured exercise | 1.2 |
| LightlyActive | 1 to 3 days per week | 1.375 |
| ModeratelyActive | 3 to 5 days per week | 1.55 |
| VeryActive | 6 to 7 days per week | 1.725 |
| SuperActive | Intense sessions twice a day or physical labor | 1.9 |

### Deurenberg BFP and LBM

- `BMI = weightKg / (heightMeters * heightMeters)`
- `BFP = (1.20 * BMI) + (0.23 * age) - (10.8 * genderFactor) - 5.4` (`genderFactor` is `1.0` for male and `0.0` for female, clamped to `0..100`)
- `LBM % = 100 - BFP`

These estimates guide coaching conversations and nutrition targets. They are general fitness reference values, not medical diagnoses.
