using System.Data;
using System.Data.Common;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Services.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitnessHome.Infrastructure.Services;

public sealed class AdminService : IAdminService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<AdminService> _logger;

    public AdminService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        ILogger<AdminService> logger)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(DateOnly date, CancellationToken ct = default)
    {
        DateOnly monthStart = new(date.Year, date.Month, 1);
        DateOnly nextMonthStart = monthStart.AddMonths(1);
        DateOnly expiringLimit = date.AddDays(7);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int dailyAttendance = await db.Attendances
                .AsNoTracking()
                .Where(a => a.AttendanceDate == date && a.Status == AttendanceStatus.Attended)
                .Select(a => a.MemberId)
                .Distinct()
                .CountAsync(ct)
                .ConfigureAwait(false);

            decimal monthlyRevenue = await db.PaymentTransactions
                .AsNoTracking()
                .Where(t => t.TransactionDate >= monthStart
                    && t.TransactionDate < nextMonthStart
                    && t.Status == PaymentStatus.Success)
                .SumAsync(t => (decimal?)t.Amount, ct)
                .ConfigureAwait(false) ?? 0m;

            int activeMembers = await (
                from m in db.Members.AsNoTracking()
                join a in db.Accounts.AsNoTracking() on m.Email equals a.Email
                where a.IsActive
                select m.MemberId)
                .CountAsync(ct)
                .ConfigureAwait(false);

            int expiringSoon = await db.Members
                .AsNoTracking()
                .CountAsync(m => m.PlanExpiry.HasValue && m.PlanExpiry.Value >= date && m.PlanExpiry.Value <= expiringLimit, ct)
                .ConfigureAwait(false);

            int pendingCash = await db.PaymentTransactions
                .AsNoTracking()
                .CountAsync(t => t.Status == PaymentStatus.Pending, ct)
                .ConfigureAwait(false);

            int openInquiries = await db.Inquiries
                .AsNoTracking()
                .CountAsync(i => i.RecipientRole == InquiryRecipientRole.Administrator && i.Status == InquiryStatus.Open, ct)
                .ConfigureAwait(false);

            return new AdminDashboardSummaryDto(
                dailyAttendance,
                monthlyRevenue,
                activeMembers,
                expiringSoon,
                pendingCash,
                openInquiries);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error loading admin dashboard summary.");
            throw new DatabaseUnavailableException("Unable to load facility metrics.", ex);
        }
    }

    public async Task<PagedResult<AdminMemberRowDto>> GetMembersPageAsync(
        string? search,
        int pageIndex,
        int pageSize = 12,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(0, pageIndex);
        int safeSize = Math.Clamp(pageSize, 1, 100);
        string? term = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToLowerInvariant();
        bool hasIdMatch = MemberIdFormatter.TryParseMemberId(search, out int parsedMemberId);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var query =
                from m in db.Members.AsNoTracking()
                join a in db.Accounts.AsNoTracking() on m.Email equals a.Email
                select new
                {
                    m,
                    a.AccountId,
                    a.IsActive,
                    PlanName = m.Plan != null ? m.Plan.PlanName : "No Plan",
                    GroupNumber = m.PlanId == null
                        ? null
                        : db.MemberGroups
                            .Where(g => g.MemberId == m.MemberId && g.PlanId == m.PlanId.Value)
                            .Select(g => (int?)g.GroupNumber)
                            .FirstOrDefault()
                };

            if (term is not null)
            {
                query = query.Where(x =>
                    (hasIdMatch && x.m.MemberId == parsedMemberId)
                    || x.m.FirstName.ToLower().Contains(term)
                    || x.m.LastName.ToLower().Contains(term)
                    || (x.m.FirstName + " " + x.m.LastName).ToLower().Contains(term)
                    || x.m.Email.ToLower().Contains(term)
                    || x.m.Phone.Contains(term));
            }

            int total = await query.CountAsync(ct).ConfigureAwait(false);

            var rows = await query
                .OrderBy(x => x.m.MemberId)
                .Skip(safePage * safeSize)
                .Take(safeSize)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            List<AdminMemberRowDto> items = rows.Select(x => new AdminMemberRowDto(
                x.m.MemberId,
                x.AccountId,
                x.m.FirstName,
                x.m.LastName,
                x.m.Email,
                x.m.Phone,
                x.m.Nic,
                x.m.Gender,
                x.m.DateOfBirth,
                x.m.Address,
                x.m.EmergencyContactName,
                x.m.EmergencyContactPhone,
                x.m.PlanId,
                x.PlanName,
                x.GroupNumber,
                x.m.PlanExpiry,
                x.IsActive)).ToList();

            return new PagedResult<AdminMemberRowDto>(items, total, safePage, safeSize);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error listing members.");
            throw new DatabaseUnavailableException("Unable to load members.", ex);
        }
    }

    public async Task<int> CreateMemberAsync(AdminCreateMemberRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactValidator.IsValidEmail(request.Email))
        {
            throw new ValidationException("Enter a valid email address.");
        }

        if (!ContactValidator.IsValidPhone(request.Phone) || !ContactValidator.IsValidPhone(request.EmergencyContactPhone))
        {
            throw new ValidationException("Phone numbers must be 10 digits.");
        }

        if (!ContactValidator.IsValidNic(request.Nic))
        {
            throw new ValidationException("NIC must be 12 digits or 9 digits followed by V or X.");
        }

        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(request.Password);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException($"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters with uppercase, lowercase, and a digit.");
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(request.Nic) ? null : request.Nic.Trim();
        string passwordHash = _passwordHasher.Hash(request.Password);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            return await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);

                RegistrationConflict conflict = await AuthService.CheckConflictsInternalAsync(db, normalizedEmail, normalizedNic, ct)
                    .ConfigureAwait(false);
                if (conflict != RegistrationConflict.None)
                {
                    throw new DuplicateRegistrationException(conflict, "Email or NIC is already registered.");
                }

                Member member = new()
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    DateOfBirth = request.DateOfBirth,
                    Nic = normalizedNic,
                    Gender = request.Gender,
                    Email = normalizedEmail,
                    Phone = request.Phone.Trim(),
                    Address = request.Address.Trim(),
                    EmergencyContactName = request.EmergencyContactName.Trim(),
                    EmergencyContactPhone = request.EmergencyContactPhone.Trim(),
                    PlanId = request.PlanId,
                    PlanExpiry = today.AddMonths(1)
                };
                db.Members.Add(member);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                db.Accounts.Add(new Account
                {
                    Role = UserRole.Member,
                    Email = normalizedEmail,
                    PasswordHash = passwordHash,
                    CreatedUtc = DateTime.UtcNow,
                    IsActive = true
                });

                await GroupAllocator.AssignMemberToGroupAsync(db, member.MemberId, request.PlanId, ct).ConfigureAwait(false);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                _logger.LogInformation("Admin created MemberId={MemberId} ({Email}).", member.MemberId, normalizedEmail);
                return member.MemberId;
            }).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error creating member {Email}.", normalizedEmail);
            throw new DatabaseUnavailableException("Unable to create member.", ex);
        }
    }

    public async Task UpdateMemberAsync(AdminUpdateMemberRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactValidator.IsValidPhone(request.Phone) || !ContactValidator.IsValidPhone(request.EmergencyContactPhone))
        {
            throw new ValidationException("Phone numbers must be 10 digits.");
        }

        if (!ContactValidator.IsValidNic(request.Nic))
        {
            throw new ValidationException("NIC must be 12 digits or 9 digits followed by V or X.");
        }

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);

                Member member = await db.Members
                    .AsTracking()
                    .FirstOrDefaultAsync(m => m.MemberId == request.MemberId, ct)
                    .ConfigureAwait(false)
                    ?? throw new EntityNotFoundException($"Member {request.MemberId} was not found.");

                bool planChanged = member.PlanId != request.PlanId;

                member.FirstName = request.FirstName.Trim();
                member.LastName = request.LastName.Trim();
                member.Phone = request.Phone.Trim();
                member.Nic = string.IsNullOrWhiteSpace(request.Nic) ? null : request.Nic.Trim();
                member.Address = request.Address.Trim();
                member.EmergencyContactName = request.EmergencyContactName.Trim();
                member.EmergencyContactPhone = request.EmergencyContactPhone.Trim();
                member.PlanId = request.PlanId;
                member.PlanExpiry = request.PlanExpiry;

                if (planChanged)
                {
                    await db.MemberGroups
                        .Where(g => g.MemberId == member.MemberId)
                        .ExecuteDeleteAsync(ct)
                        .ConfigureAwait(false);

                    if (request.PlanId.HasValue)
                    {
                        await GroupAllocator.AssignMemberToGroupAsync(db, member.MemberId, request.PlanId.Value, ct).ConfigureAwait(false);
                    }
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);
            }).ConfigureAwait(false);

            _logger.LogInformation("Admin updated MemberId={MemberId}.", request.MemberId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating MemberId={MemberId}.", request.MemberId);
            throw new DatabaseUnavailableException("Unable to update member.", ex);
        }
    }

    public async Task SetAccountActiveAsync(int accountId, bool isActive, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int updated = await db.Accounts
                .Where(a => a.AccountId == accountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.IsActive, isActive)
                    .SetProperty(a => a.FailedLoginAttempts, 0)
                    .SetProperty(a => a.LockoutEndUtc, (DateTime?)null), ct)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new EntityNotFoundException($"Account {accountId} was not found.");
            }

            if (!isActive)
            {
                DateTime utcNow = DateTime.UtcNow;
                await db.UserSessions
                    .Where(s => s.AccountId == accountId && s.RevokedUtc == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct)
                    .ConfigureAwait(false);
            }

            _logger.LogInformation("Admin set AccountId={AccountId} IsActive={IsActive}.", accountId, isActive);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error toggling AccountId={AccountId}.", accountId);
            throw new DatabaseUnavailableException("Unable to update account status.", ex);
        }
    }

    public async Task ResetAccountPasswordAsync(int accountId, string newPassword, CancellationToken ct = default)
    {
        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(newPassword);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException($"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters with uppercase, lowercase, and a digit.");
        }

        string passwordHash = _passwordHasher.Hash(newPassword);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int updated = await db.Accounts
                .Where(a => a.AccountId == accountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PasswordHash, passwordHash)
                    .SetProperty(a => a.FailedLoginAttempts, 0)
                    .SetProperty(a => a.LockoutEndUtc, (DateTime?)null), ct)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new EntityNotFoundException($"Account {accountId} was not found.");
            }

            DateTime utcNow = DateTime.UtcNow;
            await db.UserSessions
                .Where(s => s.AccountId == accountId && s.RevokedUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct)
                .ConfigureAwait(false);

            _logger.LogInformation("Admin reset password for AccountId={AccountId}.", accountId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error resetting password for AccountId={AccountId}.", accountId);
            throw new DatabaseUnavailableException("Unable to reset password.", ex);
        }
    }

    public async Task<PagedResult<AdminTrainerRowDto>> GetTrainersPageAsync(
        string? search,
        int pageIndex,
        int pageSize = 12,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(0, pageIndex);
        int safeSize = Math.Clamp(pageSize, 1, 100);
        string? term = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToLowerInvariant();
        bool hasIdMatch = MemberIdFormatter.TryParseTrainerId(search, out int parsedTrainerId);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var query =
                from t in db.Trainers.AsNoTracking()
                join a in db.Accounts.AsNoTracking() on t.Email equals a.Email
                select new
                {
                    t,
                    a.AccountId,
                    a.IsActive,
                    AssignedPlansCount = db.MembershipPlans.Count(p => p.TrainerId == t.TrainerId)
                };

            if (term is not null)
            {
                query = query.Where(x =>
                    (hasIdMatch && x.t.TrainerId == parsedTrainerId)
                    || x.t.FirstName.ToLower().Contains(term)
                    || x.t.LastName.ToLower().Contains(term)
                    || x.t.Email.ToLower().Contains(term)
                    || x.t.Specialization.ToLower().Contains(term));
            }

            int total = await query.CountAsync(ct).ConfigureAwait(false);

            var rows = await query
                .OrderBy(x => x.t.TrainerId)
                .Skip(safePage * safeSize)
                .Take(safeSize)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            List<AdminTrainerRowDto> items = rows.Select(x => new AdminTrainerRowDto(
                x.t.TrainerId,
                x.AccountId,
                x.t.FirstName,
                x.t.LastName,
                x.t.Email,
                x.t.Phone,
                x.t.Nic,
                x.t.Gender,
                x.t.DateOfBirth,
                x.t.Address,
                x.t.Salary,
                x.t.Specialization,
                x.t.HiredDate,
                x.AssignedPlansCount,
                x.IsActive)).ToList();

            return new PagedResult<AdminTrainerRowDto>(items, total, safePage, safeSize);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error listing trainers.");
            throw new DatabaseUnavailableException("Unable to load trainers.", ex);
        }
    }

    public async Task<int> CreateTrainerAsync(AdminCreateTrainerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactValidator.IsValidEmail(request.Email))
        {
            throw new ValidationException("Enter a valid email address.");
        }

        if (!ContactValidator.IsValidPhone(request.Phone))
        {
            throw new ValidationException("Phone number must be 10 digits.");
        }

        if (!ContactValidator.IsValidNic(request.Nic))
        {
            throw new ValidationException("NIC must be 12 digits or 9 digits followed by V or X.");
        }

        if (request.Salary < 0)
        {
            throw new ValidationException("Salary cannot be negative.");
        }

        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(request.Password);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException($"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters with uppercase, lowercase, and a digit.");
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(request.Nic) ? null : request.Nic.Trim();
        string passwordHash = _passwordHasher.Hash(request.Password);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            return await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                RegistrationConflict conflict = await AuthService.CheckConflictsInternalAsync(db, normalizedEmail, normalizedNic, ct)
                    .ConfigureAwait(false);
                if (conflict != RegistrationConflict.None)
                {
                    throw new DuplicateRegistrationException(conflict, "Email or NIC is already registered.");
                }

                Trainer trainer = new()
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    DateOfBirth = request.DateOfBirth,
                    Nic = normalizedNic,
                    Gender = request.Gender,
                    Email = normalizedEmail,
                    Phone = request.Phone.Trim(),
                    Address = request.Address.Trim(),
                    Salary = request.Salary,
                    Specialization = request.Specialization.Trim(),
                    HiredDate = request.HiredDate
                };
                db.Trainers.Add(trainer);

                db.Accounts.Add(new Account
                {
                    Role = UserRole.Trainer,
                    Email = normalizedEmail,
                    PasswordHash = passwordHash,
                    CreatedUtc = DateTime.UtcNow,
                    IsActive = true
                });

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                _logger.LogInformation("Admin created TrainerId={TrainerId} ({Email}).", trainer.TrainerId, normalizedEmail);
                return trainer.TrainerId;
            }).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error creating trainer {Email}.", normalizedEmail);
            throw new DatabaseUnavailableException("Unable to create trainer.", ex);
        }
    }

    public async Task UpdateTrainerAsync(AdminUpdateTrainerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactValidator.IsValidPhone(request.Phone))
        {
            throw new ValidationException("Phone number must be 10 digits.");
        }

        if (!ContactValidator.IsValidNic(request.Nic))
        {
            throw new ValidationException("NIC must be 12 digits or 9 digits followed by V or X.");
        }

        if (request.Salary < 0)
        {
            throw new ValidationException("Salary cannot be negative.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            Trainer trainer = await db.Trainers
                .AsTracking()
                .FirstOrDefaultAsync(t => t.TrainerId == request.TrainerId, ct)
                .ConfigureAwait(false)
                ?? throw new EntityNotFoundException($"Trainer {request.TrainerId} was not found.");

            trainer.FirstName = request.FirstName.Trim();
            trainer.LastName = request.LastName.Trim();
            trainer.Phone = request.Phone.Trim();
            trainer.Nic = string.IsNullOrWhiteSpace(request.Nic) ? null : request.Nic.Trim();
            trainer.Address = request.Address.Trim();
            trainer.Salary = request.Salary;
            trainer.Specialization = request.Specialization.Trim();

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Admin updated TrainerId={TrainerId}.", request.TrainerId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating TrainerId={TrainerId}.", request.TrainerId);
            throw new DatabaseUnavailableException("Unable to update trainer.", ex);
        }
    }

    public async Task<PagedResult<AdminTransactionRowDto>> GetTransactionsPageAsync(
        PaymentStatus? statusFilter,
        int pageIndex,
        int pageSize = 12,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(0, pageIndex);
        int safeSize = Math.Clamp(pageSize, 1, 100);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            IQueryable<PaymentTransaction> query = db.PaymentTransactions.AsNoTracking();
            if (statusFilter.HasValue)
            {
                query = query.Where(t => t.Status == statusFilter.Value);
            }

            int total = await query.CountAsync(ct).ConfigureAwait(false);

            var rows = await query
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.TransactionId)
                .Skip(safePage * safeSize)
                .Take(safeSize)
                .Select(t => new
                {
                    t.TransactionId,
                    t.MemberId,
                    MemberFirstName = t.Member != null ? t.Member.FirstName : null,
                    MemberLastName = t.Member != null ? t.Member.LastName : null,
                    t.TransactionDate,
                    t.PaymentMethod,
                    t.Amount,
                    t.Remarks,
                    t.Status
                })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            List<AdminTransactionRowDto> items = rows.Select(r => new AdminTransactionRowDto(
                r.TransactionId,
                r.MemberId,
                r.MemberId.HasValue
                    ? $"{r.MemberFirstName} {r.MemberLastName} ({MemberIdFormatter.FormatMemberId(r.MemberId.Value)})".Trim()
                    : "Unassigned",
                r.TransactionDate,
                r.PaymentMethod,
                r.Amount,
                r.Remarks,
                r.Status)).ToList();

            return new PagedResult<AdminTransactionRowDto>(items, total, safePage, safeSize);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error listing facility transactions.");
            throw new DatabaseUnavailableException("Unable to load payment transactions.", ex);
        }
    }

    public async Task SettleCashPaymentAsync(int transactionId, PaymentStatus newStatus, CancellationToken ct = default)
    {
        if (newStatus == PaymentStatus.Pending)
        {
            throw new ValidationException("Select Success or Failed when settling a pending payment.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int updated = await db.PaymentTransactions
                .Where(t => t.TransactionId == transactionId && t.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, newStatus), ct)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new EntityNotFoundException($"Pending transaction {transactionId} was not found.");
            }

            _logger.LogInformation("Admin settled TransactionId={TransactionId} to {Status}.", transactionId, newStatus);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error settling TransactionId={TransactionId}.", transactionId);
            throw new DatabaseUnavailableException("Unable to update payment status.", ex);
        }
    }
}
