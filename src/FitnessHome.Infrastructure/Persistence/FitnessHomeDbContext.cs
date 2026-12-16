using FitnessHome.Core.Entities;
using FitnessHome.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace FitnessHome.Infrastructure.Persistence;

public sealed class FitnessHomeDbContext : DbContext
{
    public FitnessHomeDbContext(DbContextOptions<FitnessHomeDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<PlanBenefit> PlanBenefits => Set<PlanBenefit>();
    public DbSet<MemberGroup> MemberGroups => Set<MemberGroup>();
    public DbSet<ClassSchedule> ClassSchedules => Set<ClassSchedule>();
    public DbSet<AttendanceRecord> Attendances => Set<AttendanceRecord>();
    public DbSet<MemberAssessment> MemberAssessments => Set<MemberAssessment>();
    public DbSet<MemberAssessmentHistory> MemberAssessmentHistories => Set<MemberAssessmentHistory>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PlanPurchase> PlanPurchases => Set<PlanPurchase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        bool isSqlServer = Database.IsSqlServer();
        modelBuilder.ApplyFitnessHomeConfigurations(isSqlServer);
    }
}
