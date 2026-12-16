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

public sealed class ScheduleService : IScheduleService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<ScheduleService> _logger;

    public ScheduleService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<ScheduleService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<MemberScheduleItemDto>> GetMemberScheduleForDateAsync(
        int memberId,
        int? planId,
        DateOnly date,
        CancellationToken ct = default)
    {
        if (planId is null)
        {
            return [];
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var rows = await (
                from g in db.MemberGroups.AsNoTracking()
                where g.MemberId == memberId && g.PlanId == planId.Value
                join c in db.ClassSchedules.AsNoTracking()
                    on new { g.PlanId, g.GroupNumber } equals new { c.PlanId, c.GroupNumber }
                where c.ClassDate == date && !c.IsCanceled
                orderby c.StartTime
                select new
                {
                    c.ClassId,
                    c.ClassName,
                    c.TrainerId,
                    TrainerFullName = c.Trainer != null ? c.Trainer.FirstName + " " + c.Trainer.LastName : "Unknown Trainer",
                    c.ClassDate,
                    c.StartTime,
                    c.EndTime,
                    AttendanceStatus = db.Attendances
                        .Where(a => a.ClassId == c.ClassId && a.MemberId == memberId && a.AttendanceDate == date)
                        .Select(a => (AttendanceStatus?)a.Status)
                        .FirstOrDefault()
                })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return rows.Select(r => new MemberScheduleItemDto(
                r.ClassId,
                r.ClassName,
                r.TrainerId,
                r.TrainerFullName,
                r.ClassDate.ToDateTime(r.StartTime),
                r.ClassDate.ToDateTime(r.EndTime),
                r.AttendanceStatus)).ToList();
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving member schedule for MemberId={MemberId} on {Date}.", memberId, date);
            throw new DatabaseUnavailableException("Unable to load member schedule.", ex);
        }
    }

    public Task<IReadOnlyList<StaffScheduleItemDto>> GetTrainerScheduleForDateAsync(
        int trainerId,
        DateOnly date,
        CancellationToken ct = default) =>
        GetStaffScheduleInternalAsync(trainerId, date, ct);

    public Task<IReadOnlyList<StaffScheduleItemDto>> GetAllScheduleForDateAsync(
        DateOnly date,
        CancellationToken ct = default) =>
        GetStaffScheduleInternalAsync(trainerId: null, date, ct);

    public async Task<IReadOnlyList<PlanGroupOptionDto>> GetTrainerPlanGroupsAsync(
        int trainerId,
        CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var plans = await db.MembershipPlans
                .AsNoTracking()
                .Where(p => p.TrainerId == trainerId)
                .OrderBy(p => p.PlanId)
                .Select(p => new { p.PlanId, p.PlanName })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            if (plans.Count == 0)
            {
                plans = await db.MembershipPlans
                    .AsNoTracking()
                    .OrderBy(p => p.PlanId)
                    .Select(p => new { p.PlanId, p.PlanName })
                    .ToListAsync(ct)
                    .ConfigureAwait(false);
            }

            List<int> planIds = plans.Select(p => p.PlanId).ToList();

            var groupCounts = await db.MemberGroups
                .AsNoTracking()
                .Where(g => planIds.Contains(g.PlanId))
                .GroupBy(g => new { g.PlanId, g.GroupNumber })
                .Select(g => new { g.Key.PlanId, g.Key.GroupNumber, Count = g.Count() })
                .OrderBy(x => x.PlanId)
                .ThenBy(x => x.GroupNumber)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            List<PlanGroupOptionDto> options = [];
            foreach (var plan in plans)
            {
                var groupsForPlan = groupCounts.Where(g => g.PlanId == plan.PlanId).ToList();
                if (groupsForPlan.Count == 0)
                {
                    options.Add(new PlanGroupOptionDto(plan.PlanId, plan.PlanName, 1, 0));
                    continue;
                }

                foreach (var grp in groupsForPlan)
                {
                    options.Add(new PlanGroupOptionDto(plan.PlanId, plan.PlanName, grp.GroupNumber, grp.Count));
                }
            }

            return options;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error loading plan groups for TrainerId={TrainerId}.", trainerId);
            throw new DatabaseUnavailableException("Unable to load plan groups.", ex);
        }
    }

    public async Task<int> CreateClassAsync(CreateClassRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string className = request.ClassName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(className) || className.Length > 50)
        {
            throw new ValidationException("Class name must be between 1 and 50 characters.");
        }

        if (request.GroupNumber < 1)
        {
            throw new ValidationException("Group number must be 1 or greater.");
        }

        if (request.EndTime <= request.StartTime)
        {
            throw new ValidationException("Class end time must be later than start time.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            bool hasOverlap = await db.ClassSchedules
                .AsNoTracking()
                .AnyAsync(c =>
                    c.TrainerId == request.TrainerId
                    && c.ClassDate == request.ClassDate
                    && !c.IsCanceled
                    && c.StartTime < request.EndTime
                    && c.EndTime > request.StartTime, ct)
                .ConfigureAwait(false);

            if (hasOverlap)
            {
                throw new ValidationException("This class overlaps with another scheduled class for the trainer on that day.");
            }

            ClassSchedule entity = new()
            {
                ClassName = className,
                TrainerId = request.TrainerId,
                PlanId = request.PlanId,
                GroupNumber = request.GroupNumber,
                ClassDate = request.ClassDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                IsCanceled = false
            };

            db.ClassSchedules.Add(entity);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            _logger.LogInformation(
                "Created ClassId={ClassId} ({ClassName}) for TrainerId={TrainerId}, PlanId={PlanId}, Group={GroupNumber} on {Date}.",
                entity.ClassId, entity.ClassName, entity.TrainerId, entity.PlanId, entity.GroupNumber, entity.ClassDate);

            return entity.ClassId;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error creating class {ClassName} for TrainerId={TrainerId}.", className, request.TrainerId);
            throw new DatabaseUnavailableException("Unable to schedule class.", ex);
        }
    }

    public async Task CancelClassAsync(int classId, int? requestingTrainerId = null, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            IQueryable<ClassSchedule> query = db.ClassSchedules.Where(c => c.ClassId == classId);
            if (requestingTrainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == requestingTrainerId.Value);
            }

            int updated = await query
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsCanceled, true), ct)
                .ConfigureAwait(false);

            if (updated == 0)
            {
                throw new EntityNotFoundException($"Class {classId} was not found.");
            }

            _logger.LogInformation("Canceled ClassId={ClassId}.", classId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error canceling ClassId={ClassId}.", classId);
            throw new DatabaseUnavailableException("Unable to cancel class.", ex);
        }
    }

    public async Task DeleteClassAsync(int classId, int? requestingTrainerId = null, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            bool hasAttendance = await db.Attendances.AnyAsync(a => a.ClassId == classId, ct).ConfigureAwait(false);
            if (hasAttendance)
            {
                throw new ValidationException("Classes with recorded attendance cannot be deleted. Cancel the class instead.");
            }

            IQueryable<ClassSchedule> query = db.ClassSchedules.Where(c => c.ClassId == classId);
            if (requestingTrainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == requestingTrainerId.Value);
            }

            int deleted = await query.ExecuteDeleteAsync(ct).ConfigureAwait(false);
            if (deleted == 0)
            {
                throw new EntityNotFoundException($"Class {classId} was not found.");
            }

            _logger.LogInformation("Deleted ClassId={ClassId}.", classId);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error deleting ClassId={ClassId}.", classId);
            throw new DatabaseUnavailableException("Unable to delete class.", ex);
        }
    }

    private async Task<IReadOnlyList<StaffScheduleItemDto>> GetStaffScheduleInternalAsync(
        int? trainerId,
        DateOnly date,
        CancellationToken ct)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            IQueryable<ClassSchedule> query = db.ClassSchedules.AsNoTracking().Where(c => c.ClassDate == date);
            if (trainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == trainerId.Value);
            }

            var rows = await query
                .OrderBy(c => c.StartTime)
                .Select(c => new
                {
                    c.ClassId,
                    c.ClassName,
                    c.TrainerId,
                    TrainerFullName = c.Trainer != null ? c.Trainer.FirstName + " " + c.Trainer.LastName : "Unknown Trainer",
                    c.PlanId,
                    PlanName = c.Plan != null ? c.Plan.PlanName : "Unknown Plan",
                    c.GroupNumber,
                    c.ClassDate,
                    c.StartTime,
                    c.EndTime,
                    c.IsCanceled
                })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            if (rows.Count == 0)
            {
                return [];
            }

            List<int> planIds = rows.Select(r => r.PlanId).Distinct().ToList();
            Dictionary<(int PlanId, int GroupNumber), int> groupSizes = (await db.MemberGroups
                .AsNoTracking()
                .Where(g => planIds.Contains(g.PlanId))
                .GroupBy(g => new { g.PlanId, g.GroupNumber })
                .Select(g => new { g.Key.PlanId, g.Key.GroupNumber, Count = g.Count() })
                .ToListAsync(ct)
                .ConfigureAwait(false))
                .ToDictionary(x => (x.PlanId, x.GroupNumber), x => x.Count);

            DateTime now = DateTime.Now;
            return rows.Select(r =>
            {
                DateTime start = r.ClassDate.ToDateTime(r.StartTime);
                DateTime end = r.ClassDate.ToDateTime(r.EndTime);
                ClassStatus status = r.IsCanceled
                    ? ClassStatus.Canceled
                    : now < start
                        ? ClassStatus.NotStarted
                        : now <= end
                            ? ClassStatus.InProgress
                            : ClassStatus.Finished;

                groupSizes.TryGetValue((r.PlanId, r.GroupNumber), out int studentCount);

                return new StaffScheduleItemDto(
                    r.ClassId,
                    r.ClassName,
                    r.TrainerId,
                    r.GroupNumber,
                    start,
                    end,
                    studentCount,
                    status,
                    r.PlanId,
                    r.PlanName,
                    r.TrainerFullName,
                    r.IsCanceled);
            }).ToList();
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving staff schedule on {Date}.", date);
            throw new DatabaseUnavailableException("Unable to load class schedule.", ex);
        }
    }
}

public sealed class AttendanceService : IAttendanceService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<AttendanceService> _logger;

    public AttendanceService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<AttendanceService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task MarkAttendanceAsync(
        int memberId,
        int classId,
        DateOnly date,
        AttendanceStatus status,
        CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                AttendanceRecord? existing = await db.Attendances
                    .AsTracking()
                    .FirstOrDefaultAsync(
                        a => a.MemberId == memberId && a.ClassId == classId && a.AttendanceDate == date,
                        ct)
                    .ConfigureAwait(false);

                if (existing is not null)
                {
                    existing.Status = status;
                }
                else
                {
                    db.Attendances.Add(new AttendanceRecord
                    {
                        MemberId = memberId,
                        ClassId = classId,
                        AttendanceDate = date,
                        Status = status
                    });
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);
            }).ConfigureAwait(false);

            _logger.LogInformation(
                "Marked attendance MemberId={MemberId}, ClassId={ClassId}, Date={Date}, Status={Status}.",
                memberId, classId, date, status);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating attendance for MemberId={MemberId}, ClassId={ClassId}.", memberId, classId);
            throw new DatabaseUnavailableException("Unable to update attendance.", ex);
        }
    }

    public async Task<int> CountDailyAttendanceAsync(DateOnly date, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            return await db.Attendances
                .AsNoTracking()
                .Where(a => a.AttendanceDate == date && a.Status == AttendanceStatus.Attended)
                .Select(a => a.MemberId)
                .Distinct()
                .CountAsync(ct)
                .ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error counting daily attendance for {Date}.", date);
            throw new DatabaseUnavailableException("Unable to count daily attendance.", ex);
        }
    }

    public async Task<IReadOnlyList<ClassRosterMemberDto>> GetClassRosterAsync(
        int classId,
        DateOnly date,
        CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var classInfo = await db.ClassSchedules
                .AsNoTracking()
                .Where(c => c.ClassId == classId)
                .Select(c => new { c.PlanId, c.GroupNumber })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (classInfo is null)
            {
                throw new EntityNotFoundException($"Class {classId} was not found.");
            }

            var roster = await (
                from g in db.MemberGroups.AsNoTracking()
                where g.PlanId == classInfo.PlanId && g.GroupNumber == classInfo.GroupNumber
                join m in db.Members.AsNoTracking() on g.MemberId equals m.MemberId
                orderby m.FirstName, m.LastName
                select new ClassRosterMemberDto(
                    m.MemberId,
                    m.FirstName + " " + m.LastName,
                    db.Attendances
                        .Where(a => a.ClassId == classId && a.MemberId == m.MemberId && a.AttendanceDate == date)
                        .Select(a => (AttendanceStatus?)a.Status)
                        .FirstOrDefault()))
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return roster;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error loading roster for ClassId={ClassId} on {Date}.", classId, date);
            throw new DatabaseUnavailableException("Unable to load class roster.", ex);
        }
    }

    public async Task MarkClassRosterAsync(
        int classId,
        DateOnly date,
        IReadOnlyDictionary<int, AttendanceStatus> statuses,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        if (statuses.Count == 0)
        {
            return;
        }

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                List<int> memberIds = statuses.Keys.ToList();
                Dictionary<int, AttendanceRecord> existing = await db.Attendances
                    .AsTracking()
                    .Where(a => a.ClassId == classId && a.AttendanceDate == date && memberIds.Contains(a.MemberId))
                    .ToDictionaryAsync(a => a.MemberId, ct)
                    .ConfigureAwait(false);

                foreach (KeyValuePair<int, AttendanceStatus> pair in statuses)
                {
                    if (existing.TryGetValue(pair.Key, out AttendanceRecord? record))
                    {
                        record.Status = pair.Value;
                    }
                    else
                    {
                        db.Attendances.Add(new AttendanceRecord
                        {
                            MemberId = pair.Key,
                            ClassId = classId,
                            AttendanceDate = date,
                            Status = pair.Value
                        });
                    }
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);
            }).ConfigureAwait(false);

            _logger.LogInformation("Updated roster attendance for ClassId={ClassId}, Date={Date}, Count={Count}.", classId, date, statuses.Count);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error saving roster attendance for ClassId={ClassId}.", classId);
            throw new DatabaseUnavailableException("Unable to save class roster attendance.", ex);
        }
    }
}

public sealed class AssessmentService : IAssessmentService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<AssessmentService> _logger;

    public AssessmentService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<AssessmentService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<MemberAssessmentDto> GetByMemberIdAsync(int memberId, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var data = await db.Members
                .AsNoTracking()
                .Where(m => m.MemberId == memberId)
                .Select(m => new
                {
                    m.MemberId,
                    MemberFullName = m.FirstName + " " + m.LastName,
                    m.DateOfBirth,
                    m.Gender,
                    PlanName = m.Plan != null ? m.Plan.PlanName : "No Plan",
                    HeightCm = m.Assessment != null ? (short?)m.Assessment.HeightCm : null,
                    WeightKg = m.Assessment != null ? (short?)m.Assessment.WeightKg : null,
                    ActivityLevel = m.Assessment != null ? m.Assessment.ActivityLevel : ActivityLevel.NotSpecified,
                    CalorieGoal = m.Assessment != null ? (short?)m.Assessment.CalorieGoal : null,
                    UpdatedUtc = m.Assessment != null ? (DateTime?)m.Assessment.UpdatedUtc : null
                })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (data is null)
            {
                throw new EntityNotFoundException($"Member {memberId} was not found.");
            }

            // Pull the previous snapshot (skipping the latest) so coaches can see weight and BFP change.
            var previousSnapshot = await db.MemberAssessmentHistories
                .AsNoTracking()
                .Where(h => h.MemberId == memberId)
                .OrderByDescending(h => h.RecordedUtc)
                .ThenByDescending(h => h.HistoryId)
                .Skip(1)
                .Select(h => new { h.HeightCm, h.WeightKg })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            double? previousBfp = null;
            if (previousSnapshot is not null && previousSnapshot.HeightCm > 0 && previousSnapshot.WeightKg > 0)
            {
                previousBfp = FitnessMetricsCalculator.CalculateBodyFatPercentage(
                    previousSnapshot.HeightCm,
                    previousSnapshot.WeightKg,
                    data.DateOfBirth,
                    data.Gender,
                    DateOnly.FromDateTime(DateTime.Today));
            }

            return new MemberAssessmentDto(
                data.MemberId,
                data.MemberFullName,
                data.DateOfBirth,
                data.Gender,
                data.HeightCm,
                data.WeightKg,
                data.ActivityLevel,
                data.CalorieGoal,
                data.PlanName,
                data.UpdatedUtc,
                previousSnapshot?.WeightKg,
                previousBfp);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error loading assessment for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to retrieve member assessment.", ex);
        }
    }

    public async Task UpsertAsync(
        int memberId,
        short heightCm,
        short weightKg,
        ActivityLevel activityLevel,
        short calorieGoal,
        CancellationToken ct = default)
    {
        if (heightCm < FitnessMetricsCalculator.MinRealisticHeightCm || heightCm > FitnessMetricsCalculator.MaxRealisticHeightCm
            || weightKg < FitnessMetricsCalculator.MinRealisticWeightKg || weightKg > FitnessMetricsCalculator.MaxRealisticWeightKg
            || calorieGoal < FitnessMetricsCalculator.MinCalorieGoal || calorieGoal > FitnessMetricsCalculator.MaxCalorieGoal
            || activityLevel == ActivityLevel.NotSpecified)
        {
            throw new ValidationException(
                $"Height ({FitnessMetricsCalculator.MinRealisticHeightCm}-{FitnessMetricsCalculator.MaxRealisticHeightCm} cm), " +
                $"weight ({FitnessMetricsCalculator.MinRealisticWeightKg}-{FitnessMetricsCalculator.MaxRealisticWeightKg} kg), " +
                $"calorie goal ({FitnessMetricsCalculator.MinCalorieGoal}-{FitnessMetricsCalculator.MaxCalorieGoal} kcal), " +
                "and activity level must all be valid.");
        }

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                MemberAssessment? existing = await db.MemberAssessments
                    .AsTracking()
                    .FirstOrDefaultAsync(a => a.MemberId == memberId, ct)
                    .ConfigureAwait(false);

                DateTime nowUtc = DateTime.UtcNow;
                if (existing is not null)
                {
                    existing.HeightCm = heightCm;
                    existing.WeightKg = weightKg;
                    existing.ActivityLevel = activityLevel;
                    existing.CalorieGoal = calorieGoal;
                    existing.UpdatedUtc = nowUtc;
                }
                else
                {
                    bool memberExists = await db.Members.AnyAsync(m => m.MemberId == memberId, ct).ConfigureAwait(false);
                    if (!memberExists)
                    {
                        throw new EntityNotFoundException($"Member {memberId} was not found.");
                    }

                    db.MemberAssessments.Add(new MemberAssessment
                    {
                        MemberId = memberId,
                        HeightCm = heightCm,
                        WeightKg = weightKg,
                        ActivityLevel = activityLevel,
                        CalorieGoal = calorieGoal,
                        UpdatedUtc = nowUtc
                    });
                }

                db.MemberAssessmentHistories.Add(new MemberAssessmentHistory
                {
                    MemberId = memberId,
                    HeightCm = heightCm,
                    WeightKg = weightKg,
                    ActivityLevel = activityLevel,
                    CalorieGoal = calorieGoal,
                    RecordedUtc = nowUtc
                });

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);
            }).ConfigureAwait(false);

            _logger.LogInformation("Saved assessment and history snapshot for MemberId={MemberId}.", memberId);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict updating assessment for MemberId={MemberId}.", memberId);
            throw new ConcurrencyConflictException("Assessment was modified concurrently. Please reload and try again.", ex);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error saving assessment for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to save assessment.", ex);
        }
    }
}

public sealed class FeedbackService : IFeedbackService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<FeedbackService> _logger;

    public FeedbackService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<FeedbackService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task SubmitFeedbackAsync(int memberId, int planId, string message, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ValidationException("Feedback message cannot be empty.");
        }

        string trimmed = message.Trim();
        if (trimmed.Length > 200)
        {
            throw new ValidationException("Feedback message cannot exceed 200 characters.");
        }

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            int? trainerId = await db.MembershipPlans
                .AsNoTracking()
                .Where(p => p.PlanId == planId)
                .Select(p => (int?)p.TrainerId)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (trainerId is null)
            {
                throw new EntityNotFoundException($"No trainer found for membership plan {planId}.");
            }

            db.Feedbacks.Add(new Feedback
            {
                MemberId = memberId,
                TrainerId = trainerId.Value,
                Message = trimmed,
                SubmittedDate = DateOnly.FromDateTime(DateTime.Today)
            });

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Submitted feedback from MemberId={MemberId} for TrainerId={TrainerId}.", memberId, trainerId.Value);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error submitting feedback from MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to save feedback.", ex);
        }
    }

    public async Task<IReadOnlyList<TrainerFeedbackDto>> GetLatestForTrainerAsync(
        int trainerId,
        int take = 2,
        CancellationToken ct = default)
    {
        PagedResult<TrainerFeedbackDto> page = await GetTrainerFeedbackPageAsync(trainerId, 0, Math.Clamp(take, 1, 50), ct)
            .ConfigureAwait(false);
        return page.Items;
    }

    public async Task<PagedResult<TrainerFeedbackDto>> GetTrainerFeedbackPageAsync(
        int trainerId,
        int pageIndex,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(0, pageIndex);
        int safeSize = Math.Clamp(pageSize, 1, 50);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var query = db.Feedbacks
                .AsNoTracking()
                .Where(f => f.TrainerId == trainerId);

            int total = await query.CountAsync(ct).ConfigureAwait(false);

            var rows = await query
                .OrderByDescending(f => f.SubmittedDate)
                .ThenByDescending(f => f.FeedbackId)
                .Skip(safePage * safeSize)
                .Take(safeSize)
                .Select(f => new
                {
                    f.FeedbackId,
                    f.MemberId,
                    FirstName = f.Member != null ? f.Member.FirstName : "Member",
                    LastName = f.Member != null ? f.Member.LastName : "",
                    f.Message,
                    f.SubmittedDate
                })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            List<TrainerFeedbackDto> items = rows.Select(r => new TrainerFeedbackDto(
                r.FeedbackId,
                r.MemberId,
                $"{r.FirstName} {r.LastName} ({MemberIdFormatter.FormatMemberId(r.MemberId)})".Trim(),
                r.Message,
                r.SubmittedDate)).ToList();

            return new PagedResult<TrainerFeedbackDto>(items, total, safePage, safeSize);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error loading feedback for TrainerId={TrainerId}.", trainerId);
            throw new DatabaseUnavailableException("Unable to load feedback.", ex);
        }
    }
}

public sealed class MemberService : IMemberService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionStore _sessionStore;
    private readonly IUserSessionContext _sessionContext;
    private readonly ILogger<MemberService> _logger;

    public MemberService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        ISessionStore sessionStore,
        IUserSessionContext sessionContext,
        ILogger<MemberService> logger)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _sessionStore = sessionStore;
        _sessionContext = sessionContext;
        _logger = logger;
    }

    public async Task<AuthenticatedUser> GetProfileByMemberIdAsync(int memberId, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var row = await db.Members
                .AsNoTracking()
                .Where(m => m.MemberId == memberId)
                .Select(m => new
                {
                    Member = m,
                    AccountId = db.Accounts
                        .Where(a => a.Email == m.Email)
                        .Select(a => a.AccountId)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (row is null)
            {
                throw new EntityNotFoundException($"Member {memberId} was not found.");
            }

            return UserProfileLoader.ToMemberAuthenticatedUser(row.AccountId, row.Member);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving profile for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to load member profile.", ex);
        }
    }

    public async Task<AuthenticatedUser> UpdateProfileAsync(
        int memberId,
        ProfileUpdateRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactValidator.IsValidPhone(request.Phone))
        {
            throw new ValidationException("Phone number must be exactly 10 digits.");
        }

        if (!ContactValidator.IsValidPhone(request.EmergencyContactPhone))
        {
            throw new ValidationException("Emergency contact phone must be exactly 10 digits.");
        }

        if (string.IsNullOrWhiteSpace(request.Address) || request.Address.Trim().Length > 255)
        {
            throw new ValidationException("Address is required and must be 255 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(request.EmergencyContactName) || request.EmergencyContactName.Trim().Length > 100)
        {
            throw new ValidationException("Emergency contact name is required.");
        }

        bool changingPassword = !string.IsNullOrEmpty(request.NewPassword);
        if (changingPassword)
        {
            PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(request.NewPassword);
            if (!pwEval.IsValidForSingleInput)
            {
                throw new ValidationException(
                    $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters and contain uppercase, lowercase, and a digit.");
            }
        }

        string? currentRawToken = changingPassword
            ? await _sessionStore.LoadTokenAsync(ct).ConfigureAwait(false)
            : null;
        string? currentTokenHash = string.IsNullOrWhiteSpace(currentRawToken)
            ? null
            : LocalSessionStore.ComputeTokenHash(currentRawToken);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            AuthenticatedUser updatedUser = await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

                Member? member = await db.Members
                    .AsTracking()
                    .FirstOrDefaultAsync(m => m.MemberId == memberId, ct)
                    .ConfigureAwait(false);

                if (member is null)
                {
                    throw new EntityNotFoundException($"Member {memberId} was not found.");
                }

                member.Phone = request.Phone.Trim();
                member.Address = request.Address.Trim();
                member.EmergencyContactName = request.EmergencyContactName.Trim();
                member.EmergencyContactPhone = request.EmergencyContactPhone.Trim();

                Account? account = await db.Accounts
                    .AsTracking()
                    .FirstOrDefaultAsync(a => a.Email == member.Email, ct)
                    .ConfigureAwait(false);

                if (changingPassword && account is not null)
                {
                    if (!string.IsNullOrEmpty(request.CurrentPassword))
                    {
                        PasswordVerificationStatus currentCheck = _passwordHasher.Verify(request.CurrentPassword, account.PasswordHash);
                        if (currentCheck == PasswordVerificationStatus.Failed)
                        {
                            throw new ValidationException("Current password is incorrect.");
                        }
                    }

                    account.PasswordHash = _passwordHasher.Hash(request.NewPassword!);

                    DateTime utcNow = DateTime.UtcNow;
                    await db.UserSessions
                        .Where(s => s.AccountId == account.AccountId
                            && s.RevokedUtc == null
                            && (currentTokenHash == null || s.TokenHash != currentTokenHash))
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct)
                        .ConfigureAwait(false);
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                return UserProfileLoader.ToMemberAuthenticatedUser(account?.AccountId ?? 0, member);
            }).ConfigureAwait(false);

            if (_sessionContext.CurrentUser?.ProfileId == memberId && _sessionContext.CurrentUser.Role == UserRole.Member)
            {
                _sessionContext.SetSession(updatedUser);
            }

            _logger.LogInformation("Updated profile for MemberId={MemberId}.", memberId);
            return updatedUser;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict updating profile for MemberId={MemberId}.", memberId);
            throw new ConcurrencyConflictException("Profile was modified elsewhere. Please reload.", ex);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error updating profile for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to update profile.", ex);
        }
    }

    public async Task<MemberPlanSummaryDto> GetCurrentPlanSummaryAsync(int memberId, CancellationToken ct = default)
    {
        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var data = await db.Members
                .AsNoTracking()
                .Where(m => m.MemberId == memberId)
                .Select(m => new
                {
                    m.PlanId,
                    PlanName = m.Plan != null ? m.Plan.PlanName : "No Plan",
                    MonthlyFee = m.Plan != null ? m.Plan.MonthlyFee : 0m,
                    m.PlanExpiry,
                    GroupNumber = m.PlanId == null
                        ? null
                        : db.MemberGroups
                            .Where(g => g.MemberId == memberId && g.PlanId == m.PlanId.Value)
                            .Select(g => (int?)g.GroupNumber)
                            .FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (data is null)
            {
                throw new EntityNotFoundException($"Member {memberId} was not found.");
            }

            int remainingDays = 0;
            if (data.PlanExpiry.HasValue)
            {
                DateOnly today = DateOnly.FromDateTime(DateTime.Today);
                remainingDays = Math.Max(0, data.PlanExpiry.Value.DayNumber - today.DayNumber);
            }

            return new MemberPlanSummaryDto(
                data.PlanId,
                data.PlanName,
                data.MonthlyFee,
                data.PlanExpiry,
                data.GroupNumber,
                remainingDays);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving plan summary for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to load plan summary.", ex);
        }
    }
}
