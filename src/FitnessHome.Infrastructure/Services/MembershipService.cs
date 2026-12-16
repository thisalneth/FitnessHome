using System.Data;
using System.Data.Common;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Services.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FitnessHome.Infrastructure.Services;

public sealed class MembershipService : IMembershipService
{
    private const string PlansCacheKey = "FitnessHome_AllMembershipPlans";

    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IMemoryCache _cache;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IUserSessionContext _sessionContext;
    private readonly ILogger<MembershipService> _logger;

    public MembershipService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IMemoryCache cache,
        IPaymentGateway paymentGateway,
        IUserSessionContext sessionContext,
        ILogger<MembershipService> logger)
    {
        _dbFactory = dbFactory;
        _cache = cache;
        _paymentGateway = paymentGateway;
        _sessionContext = sessionContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<MembershipPlanDto>> GetAllPlansAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(PlansCacheKey, out IReadOnlyList<MembershipPlanDto>? cached) && cached is not null)
        {
            return cached;
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            List<MembershipPlanDto> plans = await db.MembershipPlans
                .AsNoTracking()
                .OrderBy(p => p.PlanId)
                .Select(p => new MembershipPlanDto(
                    p.PlanId,
                    p.TrainerId,
                    p.PlanName,
                    p.MonthlyFee,
                    p.Benefits.OrderBy(b => b.BenefitId).Select(b => b.Benefit).ToList()))
                .ToListAsync(ct)
                .ConfigureAwait(false);

            IReadOnlyList<MembershipPlanDto> snapshot = plans.AsReadOnly();
            _cache.Set(PlansCacheKey, snapshot, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(5),
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            });

            return snapshot;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving membership plans.");
            throw new DatabaseUnavailableException("Unable to load membership plans.", ex);
        }
    }

    public async Task<MembershipPlanDto?> GetPlanByIdAsync(int planId, CancellationToken ct = default)
    {
        IReadOnlyList<MembershipPlanDto> allPlans = await GetAllPlansAsync(ct).ConfigureAwait(false);
        return allPlans.FirstOrDefault(p => p.PlanId == planId);
    }

    public void InvalidateCatalogCache() => _cache.Remove(PlansCacheKey);

    public async Task<PlanPurchaseResult> PurchaseAndAssignPlanAsync(
        int memberId,
        int planId,
        PaymentMethod paymentMethod,
        CardPaymentDetails? cardDetails = null,
        CancellationToken ct = default)
    {
        try
        {
            MembershipPlan? targetPlan;
            await using (FitnessHomeDbContext lookupDb = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false))
            {
                targetPlan = await lookupDb.MembershipPlans
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PlanId == planId, ct)
                    .ConfigureAwait(false);
            }

            if (targetPlan is null)
            {
                throw new EntityNotFoundException($"Membership plan {planId} was not found.");
            }

            PaymentStatus paymentStatus;
            if (paymentMethod == PaymentMethod.Cash)
            {
                paymentStatus = PaymentStatus.Pending;
            }
            else
            {
                if (cardDetails is null)
                {
                    paymentStatus = PaymentStatus.Failed;
                }
                else
                {
                    PaymentGatewayResult gw = await _paymentGateway
                        .ProcessCardPaymentAsync(cardDetails, targetPlan.MonthlyFee, paymentMethod, ct)
                        .ConfigureAwait(false);
                    paymentStatus = gw.Status;
                }
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            return await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);

                Member? member = await db.Members
                    .AsTracking()
                    .FirstOrDefaultAsync(m => m.MemberId == memberId, ct)
                    .ConfigureAwait(false);

                if (member is null)
                {
                    throw new EntityNotFoundException($"Member {memberId} was not found.");
                }

                PaymentTransaction paymentTx = new()
                {
                    MemberId = memberId,
                    TransactionDate = today,
                    PaymentMethod = paymentMethod,
                    Amount = targetPlan.MonthlyFee,
                    Remarks = member.PlanId == planId ? "Plan Renewal" : "Membership",
                    Status = paymentStatus
                };
                db.PaymentTransactions.Add(paymentTx);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                if (paymentStatus == PaymentStatus.Failed)
                {
                    await tx.CommitAsync(ct).ConfigureAwait(false);
                    return new PlanPurchaseResult(false, PaymentStatus.Failed, paymentTx.TransactionId);
                }

                bool isSamePlanRenewal = member.PlanId == planId;
                DateOnly baseExpiry = isSamePlanRenewal && member.PlanExpiry.HasValue && member.PlanExpiry.Value > today
                    ? member.PlanExpiry.Value
                    : today;
                DateOnly newExpiry = baseExpiry.AddMonths(1);

                bool alreadyInGroupForPlan = isSamePlanRenewal && await db.MemberGroups
                    .AnyAsync(g => g.MemberId == memberId && g.PlanId == planId, ct)
                    .ConfigureAwait(false);

                if (!alreadyInGroupForPlan)
                {
                    await db.MemberGroups
                        .Where(g => g.MemberId == memberId)
                        .ExecuteDeleteAsync(ct)
                        .ConfigureAwait(false);
                }

                member.PlanId = planId;
                member.PlanExpiry = newExpiry;
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                if (!alreadyInGroupForPlan)
                {
                    await GroupAllocator.AssignMemberToGroupAsync(db, memberId, planId, ct).ConfigureAwait(false);
                }

                db.PlanPurchases.Add(new PlanPurchase
                {
                    PlanId = planId,
                    MemberId = memberId,
                    TransactionId = paymentTx.TransactionId,
                    ExpirationDate = newExpiry
                });
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                int accountId = await db.Accounts
                    .Where(a => a.Email == member.Email)
                    .Select(a => a.AccountId)
                    .FirstOrDefaultAsync(ct)
                    .ConfigureAwait(false);

                await tx.CommitAsync(ct).ConfigureAwait(false);

                AuthenticatedUser updatedUser = UserProfileLoader.ToMemberAuthenticatedUser(accountId, member);
                if (_sessionContext.CurrentUser?.ProfileId == memberId && _sessionContext.CurrentUser.Role == UserRole.Member)
                {
                    _sessionContext.SetSession(updatedUser);
                }

                _logger.LogInformation(
                    "Assigned PlanId={PlanId} to MemberId={MemberId} via TransactionId={TransactionId} ({Status}).",
                    planId, memberId, paymentTx.TransactionId, paymentStatus);

                return new PlanPurchaseResult(true, paymentStatus, paymentTx.TransactionId, updatedUser);
            }).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error purchasing PlanId={PlanId} for MemberId={MemberId}.", planId, memberId);
            throw new DatabaseUnavailableException("Unable to complete membership purchase.", ex);
        }
    }

    public async Task<MembershipPlanDto> SavePlanAsync(SaveMembershipPlanRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string trimmedName = request.PlanName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 24)
        {
            throw new ValidationException("Plan name must be between 1 and 24 characters.");
        }

        if (request.MonthlyFee < 0)
        {
            throw new ValidationException("Monthly fee cannot be negative.");
        }

        List<string> cleanedBenefits = request.Benefits
            .Select(b => b?.Trim() ?? string.Empty)
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Select(b => b.Length > 200 ? b[..200] : b)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (cleanedBenefits.Count == 0)
        {
            throw new ValidationException("Add at least one benefit to the membership plan.");
        }

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            MembershipPlanDto saved = await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                bool trainerExists = await db.Trainers
                    .AnyAsync(t => t.TrainerId == request.TrainerId, ct)
                    .ConfigureAwait(false);

                if (!trainerExists)
                {
                    throw new EntityNotFoundException($"Trainer {request.TrainerId} was not found.");
                }

                bool duplicateName = await db.MembershipPlans
                    .AnyAsync(p => p.PlanName == trimmedName && (!request.PlanId.HasValue || p.PlanId != request.PlanId.Value), ct)
                    .ConfigureAwait(false);

                if (duplicateName)
                {
                    throw new ValidationException($"A membership plan named '{trimmedName}' already exists.");
                }

                MembershipPlan plan;
                if (request.PlanId.HasValue)
                {
                    plan = await db.MembershipPlans
                        .AsTracking()
                        .FirstOrDefaultAsync(p => p.PlanId == request.PlanId.Value, ct)
                        .ConfigureAwait(false)
                        ?? throw new EntityNotFoundException($"Membership plan {request.PlanId.Value} was not found.");

                    plan.PlanName = trimmedName;
                    plan.MonthlyFee = request.MonthlyFee;
                    plan.TrainerId = request.TrainerId;

                    await db.PlanBenefits
                        .Where(b => b.PlanId == plan.PlanId)
                        .ExecuteDeleteAsync(ct)
                        .ConfigureAwait(false);

                    foreach (string benefit in cleanedBenefits)
                    {
                        db.PlanBenefits.Add(new PlanBenefit { PlanId = plan.PlanId, Benefit = benefit });
                    }
                }
                else
                {
                    plan = new MembershipPlan
                    {
                        PlanName = trimmedName,
                        MonthlyFee = request.MonthlyFee,
                        TrainerId = request.TrainerId,
                        Benefits = cleanedBenefits.Select(b => new PlanBenefit { Benefit = b }).ToList()
                    };
                    db.MembershipPlans.Add(plan);
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                return new MembershipPlanDto(plan.PlanId, plan.TrainerId, plan.PlanName, plan.MonthlyFee, cleanedBenefits);
            }).ConfigureAwait(false);

            InvalidateCatalogCache();
            _logger.LogInformation("Saved MembershipPlan PlanId={PlanId}, Name={PlanName}, Fee={MonthlyFee}.", saved.PlanId, saved.PlanName, saved.MonthlyFee);
            return saved;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error saving membership plan {PlanName}.", trimmedName);
            throw new DatabaseUnavailableException("Unable to save membership plan.", ex);
        }
    }

    public async Task DeletePlanAsync(int planId, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            bool hasActiveReferences = await db.Members.AnyAsync(m => m.PlanId == planId, ct).ConfigureAwait(false)
                || await db.ClassSchedules.AnyAsync(c => c.PlanId == planId, ct).ConfigureAwait(false)
                || await db.PlanPurchases.AnyAsync(p => p.PlanId == planId, ct).ConfigureAwait(false);

            if (hasActiveReferences)
            {
                throw new ValidationException("Cannot delete a plan that has assigned members, classes, or purchase history.");
            }

            int deleted = await db.MembershipPlans
                .Where(p => p.PlanId == planId)
                .ExecuteDeleteAsync(ct)
                .ConfigureAwait(false);

            if (deleted == 0)
            {
                throw new EntityNotFoundException($"Membership plan {planId} was not found.");
            }

            InvalidateCatalogCache();
            _logger.LogInformation("Deleted MembershipPlan PlanId={PlanId}.", planId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error deleting PlanId={PlanId}.", planId);
            throw new DatabaseUnavailableException("Unable to delete membership plan.", ex);
        }
    }
}
