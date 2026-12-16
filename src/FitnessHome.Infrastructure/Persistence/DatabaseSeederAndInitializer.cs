using System.Data;
using System.Data.Common;
using System.Globalization;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitnessHome.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        ILogger<DatabaseSeeder> logger)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task BootstrapAdminAsync(
        string firstName,
        string lastName,
        string email,
        string phone,
        string? nic,
        string password,
        CancellationToken ct = default)
    {
        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(password);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException(
                $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters and contain uppercase, lowercase, and a digit.");
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(nic) ? null : nic.Trim();

        await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

            if (await db.Accounts.AnyAsync(a => a.Email == normalizedEmail, ct).ConfigureAwait(false))
            {
                _logger.LogInformation("Bootstrap skipped: account for {Email} already exists.", normalizedEmail);
                return;
            }

            db.Admins.Add(new Admin
            {
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                Email = normalizedEmail,
                Phone = phone.Trim(),
                Nic = normalizedNic
            });

            db.Accounts.Add(new Account
            {
                Role = UserRole.Administrator,
                Email = normalizedEmail,
                PasswordHash = _passwordHasher.Hash(password),
                CreatedUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Bootstrapped initial Administrator account for {Email}.", normalizedEmail);
        }).ConfigureAwait(false);
    }

    public async Task<int> BootstrapTrainerAsync(
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        string? nic,
        Gender gender,
        string email,
        string phone,
        string address,
        decimal salary,
        string specialization,
        DateOnly hiredDate,
        string password,
        CancellationToken ct = default)
    {
        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(password);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException(
                $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters and contain uppercase, lowercase, and a digit.");
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(nic) ? null : nic.Trim();

        await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

            Trainer? existing = await db.Trainers.FirstOrDefaultAsync(t => t.Email == normalizedEmail, ct).ConfigureAwait(false);
            if (existing is not null)
            {
                return existing.TrainerId;
            }

            Trainer trainer = new()
            {
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                DateOfBirth = dateOfBirth,
                Nic = normalizedNic,
                Gender = gender,
                Email = normalizedEmail,
                Phone = phone.Trim(),
                Address = address.Trim(),
                Salary = salary,
                Specialization = specialization.Trim(),
                HiredDate = hiredDate
            };
            db.Trainers.Add(trainer);

            if (!await db.Accounts.AnyAsync(a => a.Email == normalizedEmail, ct).ConfigureAwait(false))
            {
                db.Accounts.Add(new Account
                {
                    Role = UserRole.Trainer,
                    Email = normalizedEmail,
                    PasswordHash = _passwordHasher.Hash(password),
                    CreatedUtc = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Bootstrapped Trainer account for {Email} (TrainerId={TrainerId}).", normalizedEmail, trainer.TrainerId);
            return trainer.TrainerId;
        }).ConfigureAwait(false);
    }

    public async Task SeedPlansAsync(CancellationToken ct = default)
    {
        await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

        if (await db.MembershipPlans.AnyAsync(ct).ConfigureAwait(false))
        {
            _logger.LogDebug("Membership plans already exist; skipping SeedPlansAsync.");
            return;
        }

        int? trainerId = await db.Trainers
            .OrderBy(t => t.TrainerId)
            .Select(t => (int?)t.TrainerId)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        if (trainerId is null)
        {
            throw new InvalidOperationException(
                "Cannot seed membership plans because no trainer exists in the database. Create or bootstrap a trainer first.");
        }

        List<(string Name, decimal Fee, string[] Benefits)> catalog =
        [
            ("Individual", 4500.00m, [
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "Personalized fitness assessment",
                "Including diet plans",
                "Monthly progress report"
            ]),
            ("Couple", 7800.00m, [
                "Access for 2 people",
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "On-time supervision",
                "Personalized fitness assessment for each member",
                "Including diet plans",
                "Monthly progress report"
            ]),
            ("Family", 11500.00m, [
                "Access for 3-5 people",
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "On-time supervision",
                "Personalized fitness assessment for each member",
                "Including diet plans",
                "Monthly progress report",
                "Parking lot accessibility"
            ]),
            ("Basic", 3500.00m, [
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "Personalized fitness assessment",
                "Including diet plans (standard)",
                "Monthly progress report"
            ]),
            ("Premium", 8900.00m, [
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "Personalized fitness assessment",
                "Including diet plans (custom)",
                "Monthly progress report",
                "Access to sauna and steam room",
                "Towel service",
                "Priority booking for group fitness classes"
            ]),
            ("VIP", 14500.00m, [
                "Access to cardio and weight training areas",
                "Group fitness classes included",
                "Locker room access",
                "Personalized fitness assessment",
                "Including diet plans (personalized)",
                "Monthly progress report",
                "Access to sauna and steam room",
                "Towel service",
                "Priority booking for group fitness classes",
                "Unlimited guest passes",
                "Complimentary personal training session",
                "Discount on supplements & gym equipment (straps/gloves/belt, etc.)"
            ])
        ];

        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

            foreach ((string name, decimal fee, string[] benefits) in catalog)
            {
                MembershipPlan plan = new()
                {
                    TrainerId = trainerId.Value,
                    PlanName = name,
                    MonthlyFee = fee,
                    Benefits = benefits.Select(b => new PlanBenefit { Benefit = b }).ToList()
                };
                db.MembershipPlans.Add(plan);
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }).ConfigureAwait(false);

        _logger.LogInformation("Seeded {Count} default membership plans.", catalog.Count);
    }

    public async Task SeedDemoDataAsync(CancellationToken ct = default)
    {
        await BootstrapAdminAsync(
            firstName: "FitnessHome",
            lastName: "Admin",
            email: "admin@fitnesshome.local",
            phone: "0775551988",
            nic: "198819701989",
            password: "Admin@2026!Demo",
            ct: ct).ConfigureAwait(false);

        int trainerId = await BootstrapTrainerAsync(
            firstName: "FitnessHome",
            lastName: "Trainer",
            dateOfBirth: new DateOnly(1990, 5, 15),
            nic: "199013501988",
            gender: Gender.Male,
            email: "trainer@fitnesshome.local",
            phone: "0765551988",
            address: "100 Precinct Way, Nakatomi District",
            salary: 65000.00m,
            specialization: "Strength & Conditioning",
            hiredDate: new DateOnly(2024, 9, 15),
            password: "Trainer@2026!Demo",
            ct: ct).ConfigureAwait(false);

        await SeedPlansAsync(ct).ConfigureAwait(false);

        await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        if (await db.Members.AnyAsync(ct).ConfigureAwait(false))
        {
            return;
        }

        int individualPlanId = await db.MembershipPlans
            .OrderBy(p => p.PlanId)
            .Select(p => p.PlanId)
            .FirstAsync(ct)
            .ConfigureAwait(false);

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        string memberHash = _passwordHasher.Hash("Member@2026!Demo");

        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using FitnessHomeDbContext txDb = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            await using var tx = await txDb.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

            Member demoMember = new()
            {
                FirstName = "FitnessHome",
                LastName = "Member",
                DateOfBirth = new DateOnly(1988, 7, 15),
                Nic = "198819701988",
                Gender = Gender.Male,
                Email = "member@fitnesshome.local",
                Phone = "0715551988",
                Address = "2121 Nakatomi Plaza, Los Angeles",
                EmergencyContactName = "Holly Gennero",
                EmergencyContactPhone = "0775551988",
                PlanId = individualPlanId,
                PlanExpiry = today.AddMonths(1)
            };
            txDb.Members.Add(demoMember);
            await txDb.SaveChangesAsync(ct).ConfigureAwait(false);

            txDb.Accounts.Add(new Account
            {
                Role = UserRole.Member,
                Email = demoMember.Email,
                PasswordHash = memberHash,
                CreatedUtc = DateTime.UtcNow,
                IsActive = true
            });

            txDb.MemberGroups.Add(new MemberGroup
            {
                MemberId = demoMember.MemberId,
                PlanId = individualPlanId,
                GroupNumber = 1
            });

            DateTime nowUtc = DateTime.UtcNow;
            txDb.MemberAssessments.Add(new MemberAssessment
            {
                MemberId = demoMember.MemberId,
                HeightCm = 183,
                WeightKg = 82,
                ActivityLevel = ActivityLevel.VeryActive,
                CalorieGoal = 2750,
                UpdatedUtc = nowUtc
            });

            txDb.MemberAssessmentHistories.AddRange(
                new MemberAssessmentHistory
                {
                    MemberId = demoMember.MemberId,
                    HeightCm = 183,
                    WeightKg = 85,
                    ActivityLevel = ActivityLevel.ModeratelyActive,
                    CalorieGoal = 2600,
                    RecordedUtc = nowUtc.AddDays(-30)
                },
                new MemberAssessmentHistory
                {
                    MemberId = demoMember.MemberId,
                    HeightCm = 183,
                    WeightKg = 82,
                    ActivityLevel = ActivityLevel.VeryActive,
                    CalorieGoal = 2750,
                    RecordedUtc = nowUtc
                });

            PaymentTransaction demoTx = new()
            {
                MemberId = demoMember.MemberId,
                TransactionDate = today,
                PaymentMethod = PaymentMethod.Visa,
                Amount = 7200.00m,
                Remarks = "Registration",
                Status = PaymentStatus.Success
            };
            txDb.PaymentTransactions.Add(demoTx);
            await txDb.SaveChangesAsync(ct).ConfigureAwait(false);

            txDb.PlanPurchases.Add(new PlanPurchase
            {
                PlanId = individualPlanId,
                MemberId = demoMember.MemberId,
                TransactionId = demoTx.TransactionId,
                ExpirationDate = today.AddMonths(1)
            });

            txDb.ClassSchedules.AddRange(
                new ClassSchedule
                {
                    ClassName = "Strength Fundamentals",
                    TrainerId = trainerId,
                    PlanId = individualPlanId,
                    GroupNumber = 1,
                    ClassDate = today,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(9, 0),
                    IsCanceled = false
                },
                new ClassSchedule
                {
                    ClassName = "HIIT Conditioning",
                    TrainerId = trainerId,
                    PlanId = individualPlanId,
                    GroupNumber = 1,
                    ClassDate = today,
                    StartTime = new TimeOnly(17, 30),
                    EndTime = new TimeOnly(18, 30),
                    IsCanceled = false
                });

            txDb.Feedbacks.Add(new Feedback
            {
                MemberId = demoMember.MemberId,
                TrainerId = trainerId,
                Message = "Great strength progression this month. Ready to bump up working weights next week.",
                SubmittedDate = today
            });

            txDb.Inquiries.Add(new Inquiry
            {
                MemberId = demoMember.MemberId,
                RecipientRole = InquiryRecipientRole.Administrator,
                Subject = "Locker renewal inquiry",
                Message = "Can I reserve a dedicated locker near the free weights floor for next month?",
                SubmittedUtc = nowUtc,
                Status = InquiryStatus.Open
            });

            await txDb.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }).ConfigureAwait(false);

        _logger.LogInformation("Seeded development demo accounts (FitnessHome Admin, FitnessHome Trainer, FitnessHome Member), sample classes, feedback, and inquiry.");
    }
}

public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly DatabaseSeeder _seeder;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        DatabaseSeeder seeder,
        ILogger<DatabaseInitializer> logger)
    {
        _dbFactory = dbFactory;
        _seeder = seeder;
        _logger = logger;
    }

    public async Task<DatabaseHealthResult> CheckHealthAsync(CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            bool canConnect = await db.Database.CanConnectAsync(ct).ConfigureAwait(false);
            if (!canConnect)
            {
                if (db.Database.IsSqlite())
                {
                    return new DatabaseHealthResult(false, [], "SQLite database file does not exist yet.", IsEmpty: true);
                }

                return new DatabaseHealthResult(false, [], "Unable to establish a database connection.");
            }

            if (db.Database.IsSqlite())
            {
                DbConnection connection = db.Database.GetDbConnection();
                bool shouldClose = connection.State != ConnectionState.Open;
                if (shouldClose)
                {
                    await connection.OpenAsync(ct).ConfigureAwait(false);
                }

                try
                {
                    await using DbCommand cmd = connection.CreateCommand();
                    cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'accounts';";
                    object? scalar = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
                    long tableCount = scalar is long count
                        ? count
                        : Convert.ToInt64(scalar, CultureInfo.InvariantCulture);

                    return new DatabaseHealthResult(true, [], IsEmpty: tableCount == 0);
                }
                finally
                {
                    if (shouldClose && connection.State == ConnectionState.Open)
                    {
                        await connection.CloseAsync().ConfigureAwait(false);
                    }
                }
            }

            IEnumerable<string> applied = await db.Database.GetAppliedMigrationsAsync(ct).ConfigureAwait(false);
            IEnumerable<string> pending = await db.Database.GetPendingMigrationsAsync(ct).ConfigureAwait(false);
            List<string> pendingList = pending.ToList();
            bool isEmpty = !applied.Any();
            return new DatabaseHealthResult(true, pendingList, IsEmpty: isEmpty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed.");
            return new DatabaseHealthResult(false, [], ex.Message);
        }
    }

    public async Task MigrateAsync(CancellationToken ct = default)
    {
        await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        if (db.Database.IsSqlite())
        {
            await db.Database.EnsureCreatedAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Ensured SQLite database schema is created.");
            return;
        }

        await db.Database.MigrateAsync(ct).ConfigureAwait(false);
        _logger.LogInformation("Applied pending EF Core migrations.");
    }

    public Task SeedPlansAsync(CancellationToken ct = default) => _seeder.SeedPlansAsync(ct);

    public Task SeedDemoDataAsync(CancellationToken ct = default) => _seeder.SeedDemoDataAsync(ct);

    public Task BootstrapAdminAsync(
        string firstName,
        string lastName,
        string email,
        string phone,
        string? nic,
        string password,
        CancellationToken ct = default)
        => _seeder.BootstrapAdminAsync(firstName, lastName, email, phone, nic, password, ct);

    public Task<int> BootstrapTrainerAsync(
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        string? nic,
        Gender gender,
        string email,
        string phone,
        string address,
        decimal salary,
        string specialization,
        DateOnly hiredDate,
        string password,
        CancellationToken ct = default)
        => _seeder.BootstrapTrainerAsync(firstName, lastName, dateOfBirth, nic, gender, email, phone, address, salary, specialization, hiredDate, password, ct);
}
