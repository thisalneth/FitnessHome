using FitnessHome.Core.Contracts;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.EntityFrameworkCore;

namespace FitnessHome.Tests.Services;

public sealed class AuthAndRegistrationTests
{
    [Fact]
    public async Task LoginAndSessionLifecycle_EnforcesAntiEnumerationLockoutAndRevokesOnLogout()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();
        AuthService auth = env.CreateAuthService();

        AuthResult badEmail = await auth.LoginAsync("nobody@fitnesshome.local", "Admin@2026!Demo");
        AuthResult badPassword = await auth.LoginAsync("admin@fitnesshome.local", "WrongPassword1");
        Assert.False(badEmail.Succeeded);
        Assert.Equal(LoginFailureReason.InvalidCredentials, badEmail.FailureReason);
        Assert.Equal(badEmail.FailureReason, badPassword.FailureReason);

        AuthResult adminLogin = await auth.LoginAsync("admin@fitnesshome.local", "Admin@2026!Demo", persistSession: true);
        Assert.True(adminLogin.Succeeded);
        Assert.Equal(UserRole.Administrator, adminLogin.User!.Role);
        Assert.True(File.Exists(env.SessionFilePath));

        env.SessionContext.Clear();
        AuthenticatedUser? restored = await auth.TryRestoreSessionAsync();
        Assert.NotNull(restored);
        Assert.Equal("admin@fitnesshome.local", restored!.Email);

        await auth.LogoutAsync();
        Assert.False(File.Exists(env.SessionFilePath));
        Assert.Null(env.SessionContext.CurrentUser);

        await using FitnessHomeDbContext db = env.DbFactory.CreateDbContext();
        UserSession? dbSession = await db.UserSessions.FirstOrDefaultAsync();
        Assert.NotNull(dbSession);
        Assert.NotNull(dbSession!.RevokedUtc);
        Assert.Null(await auth.TryRestoreSessionAsync());
    }

    [Fact]
    public async Task Login_LocksAccountAfterFiveFailuresAndUpgradesLegacyPbkdf2Hash()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();
        AuthService auth = env.CreateAuthService();

        // Replace demo member hash with legacy PBKDF2-SHA512 to verify transparent Argon2id upgrade.
        Pbkdf2PasswordHasher legacy = new();
        string legacyHash = legacy.Hash("Member@2026!Demo");
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            await db.Accounts
                .Where(a => a.Email == "member@fitnesshome.local")
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.PasswordHash, legacyHash));
        }

        AuthResult upgraded = await auth.LoginAsync("member@fitnesshome.local", "Member@2026!Demo", persistSession: false);
        Assert.True(upgraded.Succeeded);

        await using (FitnessHomeDbContext verifyDb = env.DbFactory.CreateDbContext())
        {
            string stored = await verifyDb.Accounts
                .Where(a => a.Email == "member@fitnesshome.local")
                .Select(a => a.PasswordHash)
                .SingleAsync();
            Assert.StartsWith("$argon2id$", stored);
        }

        // Five consecutive wrong passwords trigger AccountLocked.
        for (int i = 0; i < AuthService.MaxFailedLoginAttempts - 1; i++)
        {
            AuthResult attempt = await auth.LoginAsync("trainer@fitnesshome.local", "WrongPass!99", persistSession: false);
            Assert.Equal(LoginFailureReason.InvalidCredentials, attempt.FailureReason);
        }

        AuthResult locked = await auth.LoginAsync("trainer@fitnesshome.local", "WrongPass!99", persistSession: false);
        Assert.Equal(LoginFailureReason.AccountLocked, locked.FailureReason);

        AuthResult blockedEvenWithCorrect = await auth.LoginAsync("trainer@fitnesshome.local", "Trainer@2026!Demo", persistSession: false);
        Assert.Equal(LoginFailureReason.AccountLocked, blockedEvenWithCorrect.FailureReason);
    }

    [Fact]
    public async Task RegisterMember_CommitsAtomicallyAndRollsBackOnInvalidCardOrDuplicate()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();
        AuthService auth = env.CreateAuthService();

        int vipPlanId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            vipPlanId = await db.MembershipPlans.Where(p => p.PlanName == "VIP").Select(p => p.PlanId).FirstAsync();
        }

        RegistrationResult cardFail = await auth.RegisterMemberAsync(new RegistrationRequest(
            "Holly", "Gennero", new DateOnly(1990, 3, 12), null, Gender.Female,
            "holly.gennero@test.local", "0712223344", "2121 Nakatomi Plaza", "SecurePass1!",
            "John McClane", "0715551988", vipPlanId, PaymentMethod.Visa, 17200m,
            new CardPaymentDetails("Invalid Person", "4111-1111-1111-1111", "999", "01", "29")));

        Assert.False(cardFail.Succeeded);
        Assert.True(cardFail.PaymentFailed);

        RegistrationResult reg1 = await auth.RegisterMemberAsync(new RegistrationRequest(
            "Lucy", "McClane", new DateOnly(1999, 5, 1), null, Gender.Female,
            "lucy.mcclane@test.local", "0711111111", "2121 Nakatomi Plaza", "LucyPass1!",
            "John McClane", "0715551988", vipPlanId, PaymentMethod.Cash, 17200m));

        Assert.True(reg1.Succeeded);
        Assert.True(reg1.TransactionId > 0);
        Assert.Equal("lucy.mcclane@test.local", reg1.User!.Email);

        RegistrationResult reg2 = await auth.RegisterMemberAsync(new RegistrationRequest(
            "Jack", "McClane", new DateOnly(1997, 8, 20), null, Gender.Male,
            "jack.mcclane@test.local", "0713334445", "2121 Nakatomi Plaza", "JackPass1!",
            "John McClane", "0715551988", vipPlanId, PaymentMethod.Visa, 17200m,
            new CardPaymentDetails("John McClane", "4532-0151-1283-0366", "988", "07", "29")));

        Assert.True(reg2.Succeeded);

        RegistrationResult duplicate = await auth.RegisterMemberAsync(new RegistrationRequest(
            "Dup", "User", new DateOnly(2000, 1, 1), null, Gender.Male,
            "lucy.mcclane@test.local", "0719999999", "33 Nakatomi Rd", "DupPass123!",
            "Holly Gennero", "0775551988", vipPlanId, PaymentMethod.Cash, 17200m));

        Assert.False(duplicate.Succeeded);
        Assert.Equal(RegistrationConflict.DuplicateEmail, duplicate.Conflict);

        await using FitnessHomeDbContext verifyDb = env.DbFactory.CreateDbContext();
        Assert.Equal(3, await verifyDb.Members.CountAsync());
        Assert.All(await verifyDb.PaymentTransactions.ToListAsync(), tx => Assert.NotNull(tx.MemberId));
        Assert.Equal(3, await verifyDb.PlanPurchases.CountAsync());
    }

    [Fact]
    public async Task RegisterMember_PacksUpTo24MembersPerGroupThenOpensNextGroup()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();
        AuthService auth = env.CreateAuthService();

        int basicPlanId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            basicPlanId = await db.MembershipPlans.Where(p => p.PlanName == "Basic").Select(p => p.PlanId).FirstAsync();
        }

        for (int i = 1; i <= 25; i++)
        {
            RegistrationResult res = await auth.RegisterMemberAsync(new RegistrationRequest(
                $"Member{i}", "McClane", new DateOnly(2000, 1, 1), null, Gender.Male,
                $"member{i}@group.test", $"07100000{i:D2}"[..10], "2121 Nakatomi Plaza", "GroupPass1!",
                "Holly Gennero", "0775551988", basicPlanId, PaymentMethod.Cash, 6200m));
            Assert.True(res.Succeeded);
        }

        await using FitnessHomeDbContext verifyDb = env.DbFactory.CreateDbContext();
        int group1Count = await verifyDb.MemberGroups.CountAsync(g => g.PlanId == basicPlanId && g.GroupNumber == 1);
        int group2Count = await verifyDb.MemberGroups.CountAsync(g => g.PlanId == basicPlanId && g.GroupNumber == 2);

        Assert.Equal(24, group1Count);
        Assert.Equal(1, group2Count);
    }
}
