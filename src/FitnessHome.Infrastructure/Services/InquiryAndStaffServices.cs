using System.Data.Common;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitnessHome.Infrastructure.Services;

public sealed class InquiryService : IInquiryService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<InquiryService> _logger;

    public InquiryService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<InquiryService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<int> SubmitAsync(CreateInquiryRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string subject = request.Subject?.Trim() ?? string.Empty;
        string message = request.Message?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 120)
        {
            throw new ValidationException("Subject must be between 1 and 120 characters.");
        }

        if (string.IsNullOrWhiteSpace(message) || message.Length > 1000)
        {
            throw new ValidationException("Message must be between 1 and 1000 characters.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int? trainerId = null;
            if (request.RecipientRole == InquiryRecipientRole.Trainer)
            {
                if (request.PlanId.HasValue)
                {
                    trainerId = await db.MembershipPlans
                        .AsNoTracking()
                        .Where(p => p.PlanId == request.PlanId.Value)
                        .Select(p => (int?)p.TrainerId)
                        .FirstOrDefaultAsync(ct)
                        .ConfigureAwait(false);
                }

                trainerId ??= await db.Trainers
                    .AsNoTracking()
                    .OrderBy(t => t.TrainerId)
                    .Select(t => (int?)t.TrainerId)
                    .FirstOrDefaultAsync(ct)
                    .ConfigureAwait(false);

                if (trainerId is null)
                {
                    throw new EntityNotFoundException("No trainer is available to receive this inquiry.");
                }
            }

            Inquiry inquiry = new()
            {
                MemberId = request.MemberId,
                RecipientRole = request.RecipientRole,
                TrainerId = trainerId,
                Subject = subject,
                Message = message,
                SubmittedUtc = DateTime.UtcNow,
                Status = InquiryStatus.Open
            };

            db.Inquiries.Add(inquiry);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            _logger.LogInformation(
                "Created InquiryId={InquiryId} from MemberId={MemberId} to {RecipientRole} (TrainerId={TrainerId}).",
                inquiry.InquiryId, inquiry.MemberId, inquiry.RecipientRole, inquiry.TrainerId);

            return inquiry.InquiryId;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error creating inquiry from MemberId={MemberId}.", request.MemberId);
            throw new DatabaseUnavailableException("Unable to send message.", ex);
        }
    }

    public Task<IReadOnlyList<InquiryDto>> GetForMemberAsync(int memberId, CancellationToken ct = default) =>
        QueryInquiriesAsync(q => q.Where(i => i.MemberId == memberId), ct);

    public Task<IReadOnlyList<InquiryDto>> GetForTrainerAsync(int trainerId, CancellationToken ct = default) =>
        QueryInquiriesAsync(q => q.Where(i => i.RecipientRole == InquiryRecipientRole.Trainer && i.TrainerId == trainerId), ct);

    public Task<IReadOnlyList<InquiryDto>> GetForAdminAsync(CancellationToken ct = default) =>
        QueryInquiriesAsync(q => q.Where(i => i.RecipientRole == InquiryRecipientRole.Administrator), ct);

    public async Task ReplyAndResolveAsync(int inquiryId, string replyMessage, CancellationToken ct = default)
    {
        string trimmed = replyMessage?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 1000)
        {
            throw new ValidationException("Reply message must be between 1 and 1000 characters.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            DateTime nowUtc = DateTime.UtcNow;

            int updated = await db.Inquiries
                .Where(i => i.InquiryId == inquiryId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.ReplyMessage, trimmed)
                    .SetProperty(i => i.RepliedUtc, nowUtc)
                    .SetProperty(i => i.Status, InquiryStatus.Resolved), ct)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new EntityNotFoundException($"Inquiry {inquiryId} was not found.");
            }

            _logger.LogInformation("Resolved InquiryId={InquiryId}.", inquiryId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error resolving InquiryId={InquiryId}.", inquiryId);
            throw new DatabaseUnavailableException("Unable to send inquiry reply.", ex);
        }
    }

    public async Task<int> CountResolvedRepliesForMemberAsync(int memberId, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            return await db.Inquiries
                .AsNoTracking()
                .CountAsync(i => i.MemberId == memberId && i.Status == InquiryStatus.Resolved && i.ReplyMessage != null, ct)
                .ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error counting inquiry replies for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to check notifications.", ex);
        }
    }

    private async Task<IReadOnlyList<InquiryDto>> QueryInquiriesAsync(
        Func<IQueryable<Inquiry>, IQueryable<Inquiry>> filter,
        CancellationToken ct)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var rows = await filter(db.Inquiries.AsNoTracking())
                .OrderBy(i => i.Status)
                .ThenByDescending(i => i.SubmittedUtc)
                .ThenByDescending(i => i.InquiryId)
                .Select(i => new
                {
                    i.InquiryId,
                    i.MemberId,
                    MemberFirstName = i.Member != null ? i.Member.FirstName : "Member",
                    MemberLastName = i.Member != null ? i.Member.LastName : "",
                    i.RecipientRole,
                    i.TrainerId,
                    TrainerName = i.Trainer != null ? i.Trainer.FirstName + " " + i.Trainer.LastName : null,
                    i.Subject,
                    i.Message,
                    i.SubmittedUtc,
                    i.Status,
                    i.ReplyMessage,
                    i.RepliedUtc
                })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return rows.Select(r => new InquiryDto(
                r.InquiryId,
                r.MemberId,
                $"{r.MemberFirstName} {r.MemberLastName} ({MemberIdFormatter.FormatMemberId(r.MemberId)})".Trim(),
                r.RecipientRole,
                r.TrainerId,
                r.RecipientRole == InquiryRecipientRole.Administrator ? "Administrator" : (r.TrainerName ?? "Trainer"),
                r.Subject,
                r.Message,
                r.SubmittedUtc,
                r.Status,
                r.ReplyMessage,
                r.RepliedUtc)).ToList();
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error querying inquiries.");
            throw new DatabaseUnavailableException("Unable to load inquiries.", ex);
        }
    }
}

public sealed class StaffProfileService : IStaffProfileService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionStore _sessionStore;
    private readonly IUserSessionContext _sessionContext;
    private readonly ILogger<StaffProfileService> _logger;

    public StaffProfileService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        ISessionStore sessionStore,
        IUserSessionContext sessionContext,
        ILogger<StaffProfileService> logger)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _sessionStore = sessionStore;
        _sessionContext = sessionContext;
        _logger = logger;
    }

    public async Task<AuthenticatedUser> UpdateTrainerProfileAsync(
        int trainerId,
        StaffProfileUpdateRequest request,
        CancellationToken ct = default)
    {
        ValidateCommonStaffFields(request);

        if (string.IsNullOrWhiteSpace(request.Address) || request.Address.Trim().Length > 255)
        {
            throw new ValidationException("Address is required and must be 255 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(request.Specialization) || request.Specialization.Trim().Length > 50)
        {
            throw new ValidationException("Specialization must be between 1 and 50 characters.");
        }

        string? currentTokenHash = await GetCurrentTokenHashIfChangingPasswordAsync(request.NewPassword, ct).ConfigureAwait(false);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            AuthenticatedUser updated = await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                Trainer trainer = await db.Trainers
                    .AsTracking()
                    .FirstOrDefaultAsync(t => t.TrainerId == trainerId, ct)
                    .ConfigureAwait(false)
                    ?? throw new EntityNotFoundException($"Trainer {trainerId} was not found.");

                trainer.FirstName = request.FirstName.Trim();
                trainer.LastName = request.LastName.Trim();
                trainer.Phone = request.Phone.Trim();
                trainer.Address = request.Address.Trim();
                trainer.Specialization = request.Specialization.Trim();

                Account? account = await UpdateAccountPasswordIfRequestedAsync(
                    db, trainer.Email, request.CurrentPassword, request.NewPassword, currentTokenHash, ct)
                    .ConfigureAwait(false);

                int? primaryPlanId = await db.MembershipPlans
                    .AsNoTracking()
                    .Where(p => p.TrainerId == trainerId)
                    .OrderBy(p => p.PlanId)
                    .Select(p => (int?)p.PlanId)
                    .FirstOrDefaultAsync(ct)
                    .ConfigureAwait(false);

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                return UserProfileLoader.ToTrainerAuthenticatedUser(account?.AccountId ?? 0, trainer, primaryPlanId);
            }).ConfigureAwait(false);

            if (_sessionContext.CurrentUser?.ProfileId == trainerId && _sessionContext.CurrentUser.Role == UserRole.Trainer)
            {
                _sessionContext.SetSession(updated);
            }

            _logger.LogInformation("Updated trainer profile TrainerId={TrainerId}.", trainerId);
            return updated;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating TrainerId={TrainerId}.", trainerId);
            throw new DatabaseUnavailableException("Unable to update trainer profile.", ex);
        }
    }

    public async Task<AuthenticatedUser> UpdateAdminProfileAsync(
        int adminId,
        StaffProfileUpdateRequest request,
        CancellationToken ct = default)
    {
        ValidateCommonStaffFields(request);
        string? currentTokenHash = await GetCurrentTokenHashIfChangingPasswordAsync(request.NewPassword, ct).ConfigureAwait(false);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            AuthenticatedUser updated = await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                Admin admin = await db.Admins
                    .AsTracking()
                    .FirstOrDefaultAsync(a => a.AdminId == adminId, ct)
                    .ConfigureAwait(false)
                    ?? throw new EntityNotFoundException($"Administrator {adminId} was not found.");

                admin.FirstName = request.FirstName.Trim();
                admin.LastName = request.LastName.Trim();
                admin.Phone = request.Phone.Trim();

                Account? account = await UpdateAccountPasswordIfRequestedAsync(
                    db, admin.Email, request.CurrentPassword, request.NewPassword, currentTokenHash, ct)
                    .ConfigureAwait(false);

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                return UserProfileLoader.ToAdminAuthenticatedUser(account?.AccountId ?? 0, admin);
            }).ConfigureAwait(false);

            if (_sessionContext.CurrentUser?.ProfileId == adminId && _sessionContext.CurrentUser.Role == UserRole.Administrator)
            {
                _sessionContext.SetSession(updated);
            }

            _logger.LogInformation("Updated administrator profile AdminId={AdminId}.", adminId);
            return updated;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating AdminId={AdminId}.", adminId);
            throw new DatabaseUnavailableException("Unable to update administrator profile.", ex);
        }
    }

    private static void ValidateCommonStaffFields(StaffProfileUpdateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Trim().Length > 50)
        {
            throw new ValidationException("First name must be between 1 and 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Trim().Length > 50)
        {
            throw new ValidationException("Last name must be between 1 and 50 characters.");
        }

        if (!ContactValidator.IsValidPhone(request.Phone))
        {
            throw new ValidationException("Phone number must be exactly 10 digits.");
        }

        if (!string.IsNullOrEmpty(request.NewPassword))
        {
            PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(request.NewPassword);
            if (!pwEval.IsValidForSingleInput)
            {
                throw new ValidationException(
                    $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters and contain uppercase, lowercase, and a digit.");
            }
        }
    }

    private async Task<string?> GetCurrentTokenHashIfChangingPasswordAsync(string? newPassword, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(newPassword))
        {
            return null;
        }

        string? rawToken = await _sessionStore.LoadTokenAsync(ct).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(rawToken) ? null : LocalSessionStore.ComputeTokenHash(rawToken);
    }

    private async Task<Account?> UpdateAccountPasswordIfRequestedAsync(
        FitnessHomeDbContext db,
        string email,
        string? currentPassword,
        string? newPassword,
        string? currentTokenHash,
        CancellationToken ct)
    {
        Account? account = await db.Accounts
            .AsTracking()
            .FirstOrDefaultAsync(a => a.Email == email, ct)
            .ConfigureAwait(false);

        if (!string.IsNullOrEmpty(newPassword) && account is not null)
        {
            if (string.IsNullOrEmpty(currentPassword)
                || _passwordHasher.Verify(currentPassword, account.PasswordHash) == PasswordVerificationStatus.Failed)
            {
                throw new ValidationException("Current password is incorrect.");
            }

            account.PasswordHash = _passwordHasher.Hash(newPassword);

            DateTime utcNow = DateTime.UtcNow;
            await db.UserSessions
                .Where(s => s.AccountId == account.AccountId
                    && s.RevokedUtc == null
                    && (currentTokenHash == null || s.TokenHash != currentTokenHash))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct)
                .ConfigureAwait(false);
        }

        return account;
    }
}
