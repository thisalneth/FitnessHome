using System.Reflection;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Services;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.EntityFrameworkCore;

namespace FitnessHome.Tests.Services;

public sealed class AdminAndInquiryTests
{
    [Fact]
    public void DomainValidatorsAndBmr_ValidateCardsNicsAndMifflinStJeorBmr()
    {
        DateOnly today = new(2026, 12, 14);

        Assert.True(CardValidator.PassesLuhn("4532-0151-1283-0366"));
        Assert.Equal(PaymentMethod.Visa, CardValidator.DetectBrand("4532-0151-1283-0366"));
        Assert.True(CardValidator.PassesLuhn("5425-2334-3010-9903"));
        Assert.Equal(PaymentMethod.MasterCard, CardValidator.DetectBrand("5425-2334-3010-9903"));
        Assert.False(CardValidator.PassesLuhn("4532-0151-1283-0367"));
        Assert.True(CardValidator.IsValidExpiry("07", "29", today));
        Assert.False(CardValidator.IsValidExpiry("05", "26", today));

        Assert.True(ContactValidator.IsValidNic("198819701988"));
        Assert.True(ContactValidator.IsValidNic("881971234V"));
        Assert.False(ContactValidator.IsValidNic("12345"));
        Assert.True(ContactValidator.IsValidMemberBirthDate(new DateOnly(1988, 7, 15), today));
        Assert.False(ContactValidator.IsValidMemberBirthDate(new DateOnly(2020, 1, 1), today));

        BodyCompositionMetrics metrics = FitnessMetricsCalculator.CalculateMetrics(
            183, 82, new DateOnly(1988, 7, 15), Gender.Male, ActivityLevel.VeryActive, today);

        Assert.True(metrics.BasalMetabolicRate > 1700 && metrics.BasalMetabolicRate < 1900);
        Assert.True(metrics.DailyCalorieNeeds > metrics.BasalMetabolicRate);
        Assert.True(metrics.BodyMassIndex > 20.0 && metrics.BodyMassIndex < 30.0);
    }

    [Fact]
    public async Task InquiryAndStaffServices_RouteMessagesResolveRepliesAndUpdateProfiles()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();

        int memberId, trainerId, adminId, planId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            var member = await db.Members.FirstAsync();
            memberId = member.MemberId;
            planId = member.PlanId!.Value;
            trainerId = await db.Trainers.Select(t => t.TrainerId).FirstAsync();
            adminId = await db.Admins.Select(a => a.AdminId).FirstAsync();
        }

        InquiryService inquiries = env.CreateInquiryService();
        int trainerInquiryId = await inquiries.SubmitAsync(new CreateInquiryRequest(
            memberId, InquiryRecipientRole.Trainer, planId, "Squat form check", "Can we review depth on Monday?"));

        IReadOnlyList<InquiryDto> trainerInbox = await inquiries.GetForTrainerAsync(trainerId);
        Assert.Single(trainerInbox);
        Assert.Equal(InquiryStatus.Open, trainerInbox[0].Status);

        await inquiries.ReplyAndResolveAsync(trainerInquiryId, "Yes, let's check during the 8:00 AM block.");
        Assert.Equal(1, await inquiries.CountResolvedRepliesForMemberAsync(memberId));

        StaffProfileService staff = env.CreateStaffProfileService();
        AuthenticatedUser updatedTrainer = await staff.UpdateTrainerProfileAsync(
            trainerId,
            new StaffProfileUpdateRequest("FitnessHome", "HeadCoach", "0765551999", "100 Precinct Way", "Olympic Lifting"));
        Assert.Equal("HeadCoach", updatedTrainer.LastName);
        Assert.Equal("Olympic Lifting", updatedTrainer.Specialization);

        AuthenticatedUser updatedAdmin = await staff.UpdateAdminProfileAsync(
            adminId,
            new StaffProfileUpdateRequest("FitnessHome", "Director", "0775551999"));
        Assert.Equal("Director", updatedAdmin.LastName);
    }

    [Fact]
    public async Task AdminServiceAndPlanCrud_ManageMembersTrainersPlansAndSettleCashPayments()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();

        AdminService admin = env.CreateAdminService();
        MembershipService membership = env.CreateMembershipService();
        PaymentService payment = env.CreatePaymentService();
        AuthService auth = env.CreateAuthService();

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        AdminDashboardSummaryDto initialSummary = await admin.GetDashboardSummaryAsync(today);
        Assert.Equal(1, initialSummary.ActiveMembersCount);
        Assert.Equal(1, initialSummary.OpenInquiriesCount);

        // Create a Cash renewal (Pending) and verify Admin cash settlement adds it to Monthly Revenue.
        int memberId, planId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            var m = await db.Members.FirstAsync();
            memberId = m.MemberId;
            planId = m.PlanId!.Value;
        }

        PlanPurchaseResult cashRenewal = await membership.PurchaseAndAssignPlanAsync(memberId, planId, PaymentMethod.Cash);
        Assert.True(cashRenewal.Succeeded);
        Assert.Equal(PaymentStatus.Pending, cashRenewal.Status);

        decimal revenueBefore = await payment.GetMonthlyRevenueTotalAsync(today.Year, today.Month);
        await admin.SettleCashPaymentAsync(cashRenewal.TransactionId, PaymentStatus.Success);
        decimal revenueAfter = await payment.GetMonthlyRevenueTotalAsync(today.Year, today.Month);
        Assert.Equal(revenueBefore + 4500.00m, revenueAfter);

        // Create Trainer and new Plan, verifying catalog cache invalidation.
        int newTrainerId = await admin.CreateTrainerAsync(new AdminCreateTrainerRequest(
            "Al", "Powell", new DateOnly(1985, 4, 10), null, Gender.Male,
            "al.powell@fitnesshome.local", "0761112233", "100 Precinct Way", 70000m,
            "Conditioning", today, "CoachPass!2026"));

        IReadOnlyList<MembershipPlanDto> cachedBefore = await membership.GetAllPlansAsync();
        Assert.Equal(6, cachedBefore.Count);

        MembershipPlanDto createdPlan = await membership.SavePlanAsync(new SaveMembershipPlanRequest(
            null, newTrainerId, "Athlete", 12000m, ["Dedicated strength rack", "Bi-weekly body scan"]));
        IReadOnlyList<MembershipPlanDto> cachedAfter = await membership.GetAllPlansAsync();
        Assert.Equal(7, cachedAfter.Count);

        await membership.DeletePlanAsync(createdPlan.PlanId);
        Assert.Equal(6, (await membership.GetAllPlansAsync()).Count);

        // Disable member account and confirm login is blocked with AccountDisabled.
        PagedResult<AdminMemberRowDto> membersPage = await admin.GetMembersPageAsync("FitnessHome Member", 0, 12);
        Assert.Single(membersPage.Items);
        await admin.SetAccountActiveAsync(membersPage.Items[0].AccountId, isActive: false);

        AuthResult disabledLogin = await auth.LoginAsync("member@fitnesshome.local", "Member@2026!Demo", persistSession: false);
        Assert.Equal(LoginFailureReason.AccountDisabled, disabledLogin.FailureReason);
    }

    [Fact]
    public void WinFormsDesignerCompatibility_EveryFormAndUserControlHasParameterlessConstructor()
    {
        Assembly desktopAssembly = typeof(fitness_home.Views.Admin.AdminArea).Assembly;

        List<Type> uiTypes = desktopAssembly
            .GetTypes()
            .Where(t => !t.IsAbstract && (typeof(Form).IsAssignableFrom(t) || typeof(UserControl).IsAssignableFrom(t)))
            .OrderBy(t => t.FullName)
            .ToList();

        Assert.True(uiTypes.Count >= 35, $"Expected at least 35 Forms/UserControls, found {uiTypes.Count}.");

        List<string> missingCtor = uiTypes
            .Where(t => t.GetConstructor(Type.EmptyTypes) is null)
            .Select(t => t.FullName ?? t.Name)
            .ToList();

        Assert.Empty(missingCtor);
    }
}
