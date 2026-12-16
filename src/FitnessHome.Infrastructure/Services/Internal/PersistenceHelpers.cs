using FitnessHome.Core.Contracts;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitnessHome.Infrastructure.Services.Internal;

internal static class UserProfileLoader
{
    public static async Task<AuthenticatedUser?> LoadProfileAsync(
        FitnessHomeDbContext db,
        Account account,
        CancellationToken ct)
    {
        return account.Role switch
        {
            UserRole.Administrator => await db.Admins
                .AsNoTracking()
                .Where(a => a.Email == account.Email)
                .Select(a => new AuthenticatedUser(
                    account.AccountId,
                    a.AdminId,
                    UserRole.Administrator,
                    a.FirstName,
                    a.LastName,
                    a.Email,
                    a.Phone,
                    a.Nic,
                    null, null, null, null, null, null, null, null, null, null))
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false),

            UserRole.Trainer => await db.Trainers
                .AsNoTracking()
                .Where(t => t.Email == account.Email)
                .Select(t => new AuthenticatedUser(
                    account.AccountId,
                    t.TrainerId,
                    UserRole.Trainer,
                    t.FirstName,
                    t.LastName,
                    t.Email,
                    t.Phone,
                    t.Nic,
                    t.Gender,
                    t.DateOfBirth,
                    t.Address,
                    null, null,
                    db.MembershipPlans
                        .Where(p => p.TrainerId == t.TrainerId)
                        .OrderBy(p => p.PlanId)
                        .Select(p => (int?)p.PlanId)
                        .FirstOrDefault(),
                    null,
                    t.Salary,
                    t.Specialization,
                    t.HiredDate))
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false),

            UserRole.Member => await db.Members
                .AsNoTracking()
                .Where(m => m.Email == account.Email)
                .Select(m => new AuthenticatedUser(
                    account.AccountId,
                    m.MemberId,
                    UserRole.Member,
                    m.FirstName,
                    m.LastName,
                    m.Email,
                    m.Phone,
                    m.Nic,
                    m.Gender,
                    m.DateOfBirth,
                    m.Address,
                    m.EmergencyContactName,
                    m.EmergencyContactPhone,
                    m.PlanId,
                    m.PlanExpiry,
                    null, null, null))
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false),

            _ => null
        };
    }

    public static AuthenticatedUser ToMemberAuthenticatedUser(int accountId, Member member) =>
        new(
            accountId,
            member.MemberId,
            UserRole.Member,
            member.FirstName,
            member.LastName,
            member.Email,
            member.Phone,
            member.Nic,
            member.Gender,
            member.DateOfBirth,
            member.Address,
            member.EmergencyContactName,
            member.EmergencyContactPhone,
            member.PlanId,
            member.PlanExpiry);

    public static AuthenticatedUser ToTrainerAuthenticatedUser(int accountId, Trainer trainer, int? primaryPlanId) =>
        new(
            accountId,
            trainer.TrainerId,
            UserRole.Trainer,
            trainer.FirstName,
            trainer.LastName,
            trainer.Email,
            trainer.Phone,
            trainer.Nic,
            trainer.Gender,
            trainer.DateOfBirth,
            trainer.Address,
            null,
            null,
            primaryPlanId,
            null,
            trainer.Salary,
            trainer.Specialization,
            trainer.HiredDate);

    public static AuthenticatedUser ToAdminAuthenticatedUser(int accountId, Admin admin) =>
        new(
            accountId,
            admin.AdminId,
            UserRole.Administrator,
            admin.FirstName,
            admin.LastName,
            admin.Email,
            admin.Phone,
            admin.Nic);
}

internal static class GroupAllocator
{
    public const int MaxMembersPerGroup = 24;

    public static async Task<int> AssignMemberToGroupAsync(
        FitnessHomeDbContext db,
        int memberId,
        int planId,
        CancellationToken ct)
    {
        if (db.Database.IsSqlServer())
        {
            string lockResource = $"FitnessHome_PlanGroup_{planId}";
            Microsoft.Data.SqlClient.SqlParameter resultParam = new()
            {
                ParameterName = "@result",
                SqlDbType = System.Data.SqlDbType.Int,
                Direction = System.Data.ParameterDirection.Output
            };
            Microsoft.Data.SqlClient.SqlParameter resourceParam = new("@resource", lockResource);

            await db.Database.ExecuteSqlRawAsync(
                "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;",
                [resultParam, resourceParam],
                ct).ConfigureAwait(false);

            int lockResult = resultParam.Value is int code ? code : -999;
            if (lockResult < 0)
            {
                throw new FitnessHome.Core.Exceptions.DatabaseUnavailableException(
                    $"Could not acquire group allocation lock for plan {planId} (code {lockResult}).",
                    new TimeoutException($"sp_getapplock returned {lockResult}."));
            }
        }

        List<(int GroupNumber, int MemberCount)> existingGroups = (await db.MemberGroups
            .Where(g => g.PlanId == planId)
            .GroupBy(g => g.GroupNumber)
            .Select(g => new { GroupNumber = g.Key, Count = g.Count() })
            .OrderBy(x => x.GroupNumber)
            .ToListAsync(ct)
            .ConfigureAwait(false))
            .Select(x => (x.GroupNumber, x.Count))
            .ToList();

        int assignedGroup = 1;
        foreach ((int groupNumber, int count) in existingGroups)
        {
            if (groupNumber > assignedGroup)
            {
                break;
            }

            if (count < MaxMembersPerGroup)
            {
                assignedGroup = groupNumber;
                break;
            }

            assignedGroup = groupNumber + 1;
        }

        db.MemberGroups.Add(new MemberGroup
        {
            MemberId = memberId,
            PlanId = planId,
            GroupNumber = assignedGroup
        });

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return assignedGroup;
    }
}
