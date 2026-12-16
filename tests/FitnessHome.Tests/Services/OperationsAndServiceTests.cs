using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Services;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.EntityFrameworkCore;

namespace FitnessHome.Tests.Services;

public sealed class OperationsAndServiceTests
{
    [Fact]
    public async Task MembershipService_LoadsBenefitsWithoutTruncationAndReplacesOldGroupOnUpgrade()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();
        MembershipService membership = env.CreateMembershipService();

        IReadOnlyList<MembershipPlanDto> plans = await membership.GetAllPlansAsync();
        Assert.Equal(6, plans.Count);
        MembershipPlanDto vip = plans.Single(p => p.PlanName == "VIP");
        Assert.Contains(vip.Benefits, b => b.Length > 50);

        int demoMemberId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            demoMemberId = await db.Members.Select(m => m.MemberId).FirstAsync();
        }

        PlanPurchaseResult failedUpgrade = await membership.PurchaseAndAssignPlanAsync(
            demoMemberId,
            vip.PlanId,
            PaymentMethod.Visa,
            new CardPaymentDetails("Fake", "4111 1111 1111 1111", "000", "01", "26"));

        Assert.False(failedUpgrade.Succeeded);
        Assert.Equal(PaymentStatus.Failed, failedUpgrade.Status);

        PlanPurchaseResult successUpgrade = await membership.PurchaseAndAssignPlanAsync(
            demoMemberId,
            vip.PlanId,
            PaymentMethod.MasterCard,
            new CardPaymentDetails("John McClane", "5425 2334 3010 9903", "888", "07", "29"));

        Assert.True(successUpgrade.Succeeded);
        Assert.Equal(PaymentStatus.Success, successUpgrade.Status);

        await using FitnessHomeDbContext verifyDb = env.DbFactory.CreateDbContext();
        List<MemberGroup> groups = await verifyDb.MemberGroups.Where(g => g.MemberId == demoMemberId).ToListAsync();
        Assert.Single(groups);
        Assert.Equal(vip.PlanId, groups[0].PlanId);
    }

    [Fact]
    public async Task ScheduleAndAttendanceServices_CreateCancelComputeStatusesAndLoadRoster()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();

        int memberId, trainerId, planId;
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly yesterday = today.AddDays(-1);
        DateOnly tomorrow = today.AddDays(1);

        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            Member member = await db.Members.FirstAsync();
            memberId = member.MemberId;
            planId = member.PlanId!.Value;
            trainerId = await db.Trainers.Select(t => t.TrainerId).FirstAsync();
        }

        ScheduleService schedule = env.CreateScheduleService();
        AttendanceService attendance = env.CreateAttendanceService();

        int pastFinishedClassId = await schedule.CreateClassAsync(new CreateClassRequest(
            "Yesterday Finished", trainerId, planId, 1, yesterday, new TimeOnly(9, 0), new TimeOnly(10, 0)));
        int pastCanceledClassId = await schedule.CreateClassAsync(new CreateClassRequest(
            "Yesterday Canceled", trainerId, planId, 1, yesterday, new TimeOnly(14, 0), new TimeOnly(15, 0)));
        await schedule.CancelClassAsync(pastCanceledClassId, trainerId);

        int futureClassId = await schedule.CreateClassAsync(new CreateClassRequest(
            "Tomorrow Future", trainerId, planId, 1, tomorrow, new TimeOnly(10, 0), new TimeOnly(11, 0)));

        await attendance.MarkAttendanceAsync(memberId, pastFinishedClassId, yesterday, AttendanceStatus.Absent);
        await attendance.MarkAttendanceAsync(memberId, pastFinishedClassId, yesterday, AttendanceStatus.Attended);

        Assert.Equal(1, await attendance.CountDailyAttendanceAsync(yesterday));

        IReadOnlyList<ClassRosterMemberDto> roster = await attendance.GetClassRosterAsync(pastFinishedClassId, yesterday);
        Assert.Single(roster);
        Assert.Equal(AttendanceStatus.Attended, roster[0].AttendanceStatus);

        IReadOnlyList<StaffScheduleItemDto> yesterdayStaff = await schedule.GetTrainerScheduleForDateAsync(trainerId, yesterday);
        Assert.Equal(ClassStatus.Finished, yesterdayStaff.Single(c => c.ClassId == pastFinishedClassId).Status);
        Assert.Equal(ClassStatus.Canceled, yesterdayStaff.Single(c => c.ClassId == pastCanceledClassId).Status);

        IReadOnlyList<StaffScheduleItemDto> tomorrowStaff = await schedule.GetTrainerScheduleForDateAsync(trainerId, tomorrow);
        Assert.Equal(ClassStatus.NotStarted, tomorrowStaff.Single(c => c.ClassId == futureClassId).Status);

        IReadOnlyList<MemberScheduleItemDto> memberYesterday = await schedule.GetMemberScheduleForDateAsync(memberId, planId, yesterday);
        Assert.Single(memberYesterday);
        Assert.Equal(AttendanceStatus.Attended, memberYesterday[0].AttendanceStatus);
    }

    [Fact]
    public async Task AssessmentFeedbackMemberAndPaymentServices_WorkEndToEnd()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();
        await env.Seeder.SeedDemoDataAsync();

        int memberId, trainerId, planId;
        await using (FitnessHomeDbContext db = env.DbFactory.CreateDbContext())
        {
            Member member = await db.Members.FirstAsync();
            memberId = member.MemberId;
            planId = member.PlanId!.Value;
            trainerId = await db.Trainers.Select(t => t.TrainerId).FirstAsync();

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            for (int i = 0; i < 14; i++)
            {
                db.PaymentTransactions.Add(new PaymentTransaction
                {
                    MemberId = memberId,
                    TransactionDate = today,
                    PaymentMethod = PaymentMethod.Cash,
                    Amount = 1000m,
                    Remarks = $"Installment {i + 1}",
                    Status = i < 2 ? PaymentStatus.Success : (i < 4 ? PaymentStatus.Failed : PaymentStatus.Pending)
                });
            }
            await db.SaveChangesAsync();
        }

        AssessmentService assessments = env.CreateAssessmentService();
        await assessments.UpsertAsync(memberId, 183, 80, ActivityLevel.VeryActive, 2850);
        MemberAssessmentDto updatedAssessment = await assessments.GetByMemberIdAsync(memberId);
        Assert.Equal((short)183, updatedAssessment.HeightCm);
        Assert.Equal((short)80, updatedAssessment.WeightKg);
        Assert.Equal((short)82, updatedAssessment.PreviousWeightKg);
        Assert.Equal("Individual", updatedAssessment.PlanName);

        FeedbackService feedback = env.CreateFeedbackService();
        await feedback.SubmitFeedbackAsync(memberId, planId, "Great HIIT coaching today!");
        IReadOnlyList<TrainerFeedbackDto> latestFeedback = await feedback.GetLatestForTrainerAsync(trainerId, take: 2);
        Assert.Equal(2, latestFeedback.Count);
        Assert.Contains("Great HIIT coaching today!", latestFeedback[0].Message);

        AuthService auth = env.CreateAuthService();
        await auth.LoginAsync("member@fitnesshome.local", "Member@2026!Demo", persistSession: true);

        MemberService members = env.CreateMemberService();
        await members.UpdateProfileAsync(memberId, new ProfileUpdateRequest(
            "0715556667", "2121 Nakatomi Plaza, Floor 30", "Holly Gennero", "0775556667", "NewMemberPass1!", "Member@2026!Demo"));

        Assert.False((await auth.LoginAsync("member@fitnesshome.local", "Member@2026!Demo", persistSession: false)).Succeeded);
        Assert.True((await auth.LoginAsync("member@fitnesshome.local", "NewMemberPass1!", persistSession: false)).Succeeded);

        PaymentService payments = env.CreatePaymentService();
        PagedResult<TransactionDto> page0 = await payments.GetMemberTransactionsPageAsync(memberId, 0, pageSize: 12);
        PagedResult<TransactionDto> page1 = await payments.GetMemberTransactionsPageAsync(memberId, 1, pageSize: 12);
        Assert.Equal(15, page0.TotalCount);
        Assert.Equal(12, page0.Items.Count);
        Assert.True(page0.HasNextPage);
        Assert.Equal(3, page1.Items.Count);
        Assert.False(page1.HasNextPage);

        DateTime now = DateTime.Today;
        decimal revenue = await payments.GetMonthlyRevenueTotalAsync(now.Year, now.Month);
        Assert.Equal(9200.00m, revenue);
    }

    [Fact]
    public void SimulatedCardCatalog_SimulatedCardsEnabled_ReturnsFourValidCards()
    {
        StaticOptionsMonitor<PaymentOptions> options = new(new PaymentOptions { EnableSimulatedCards = true });
        SimulatedCardCatalog catalog = new(options);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        IReadOnlyList<DemoCard> cards = catalog.GetAvailableCards();

        Assert.Equal(4, cards.Count);
        Assert.All(cards, card => Assert.True(CardValidator.IsValidCard(card.Details, card.Brand, today)));
    }

    [Fact]
    public void SimulatedCardCatalog_SimulatedCardsDisabled_ReturnsEmptyList()
    {
        StaticOptionsMonitor<PaymentOptions> options = new(new PaymentOptions { EnableSimulatedCards = false });
        SimulatedCardCatalog catalog = new(options);

        IReadOnlyList<DemoCard> cards = catalog.GetAvailableCards();

        Assert.Empty(cards);
    }

    [Fact]
    public async Task SimulatedPaymentGateway_EveryCatalogCard_IsAccepted()
    {
        await using TestEnvironment env = await TestEnvironment.CreateAsync();

        IReadOnlyList<DemoCard> cards = env.DemoCardCatalog.GetAvailableCards();

        foreach (DemoCard card in cards)
        {
            PaymentGatewayResult result = await env.PaymentGateway.ProcessCardPaymentAsync(
                card.Details,
                4500m,
                card.Brand);

            Assert.True(result.Succeeded);
            Assert.Equal(PaymentStatus.Success, result.Status);
        }
    }
}
