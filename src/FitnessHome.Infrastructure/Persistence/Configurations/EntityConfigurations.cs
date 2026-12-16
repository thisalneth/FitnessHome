using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitnessHome.Infrastructure.Persistence.Configurations;

internal static class ModelBuilderConfigurationExtensions
{
    public static void ApplyFitnessHomeConfigurations(this ModelBuilder modelBuilder, bool isSqlServer)
    {
        ConfigureAccount(modelBuilder.Entity<Account>());
        ConfigureUserSession(modelBuilder.Entity<UserSession>());
        ConfigureAdmin(modelBuilder.Entity<Admin>(), isSqlServer);
        ConfigureTrainer(modelBuilder.Entity<Trainer>(), isSqlServer);
        ConfigureMember(modelBuilder.Entity<Member>(), isSqlServer);
        ConfigureMembershipPlan(modelBuilder.Entity<MembershipPlan>());
        ConfigurePlanBenefit(modelBuilder.Entity<PlanBenefit>());
        ConfigureMemberGroup(modelBuilder.Entity<MemberGroup>());
        ConfigureClassSchedule(modelBuilder.Entity<ClassSchedule>());
        ConfigureAttendanceRecord(modelBuilder.Entity<AttendanceRecord>());
        ConfigureMemberAssessment(modelBuilder.Entity<MemberAssessment>(), isSqlServer);
        ConfigureMemberAssessmentHistory(modelBuilder.Entity<MemberAssessmentHistory>());
        ConfigureFeedback(modelBuilder.Entity<Feedback>());
        ConfigureInquiry(modelBuilder.Entity<Inquiry>());
        ConfigurePaymentTransaction(modelBuilder.Entity<PaymentTransaction>());
        ConfigurePlanPurchase(modelBuilder.Entity<PlanPurchase>());
    }

    private static void ConfigureRowVersion<TEntity>(
        EntityTypeBuilder<TEntity> builder,
        System.Linq.Expressions.Expression<Func<TEntity, byte[]>> propertyExpression,
        bool isSqlServer)
        where TEntity : class
    {
        PropertyBuilder<byte[]> prop = builder.Property(propertyExpression).HasColumnName("row_version");
        if (isSqlServer)
        {
            prop.IsRowVersion();
        }
        else
        {
            prop.IsConcurrencyToken().ValueGeneratedNever();
        }
    }

    private static void ConfigureAccount(EntityTypeBuilder<Account> b)
    {
        b.ToTable("accounts");
        b.HasKey(x => x.AccountId).HasName("PK_accounts");

        b.Property(x => x.AccountId).HasColumnName("account_id").ValueGeneratedOnAdd();
        b.Property(x => x.Role).HasColumnName("role").HasConversion<string>().IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.Email).HasColumnName("email").IsUnicode(false).HasMaxLength(100).IsRequired();
        b.Property(x => x.PasswordHash).HasColumnName("password_hash").IsUnicode(false).HasMaxLength(256).IsRequired();
        b.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        b.Property(x => x.FailedLoginAttempts).HasColumnName("failed_login_attempts").HasDefaultValue(0).IsRequired();
        b.Property(x => x.LockoutEndUtc).HasColumnName("lockout_end_utc");

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_accounts_email");
    }

    private static void ConfigureUserSession(EntityTypeBuilder<UserSession> b)
    {
        b.ToTable("user_sessions");
        b.HasKey(x => x.SessionId).HasName("PK_user_sessions");

        b.Property(x => x.SessionId).HasColumnName("session_id").ValueGeneratedOnAdd();
        b.Property(x => x.AccountId).HasColumnName("account_id").IsRequired();
        b.Property(x => x.TokenHash).HasColumnName("token_hash").IsUnicode(false).HasMaxLength(64).IsFixedLength().IsRequired();
        b.Property(x => x.MachineName).HasColumnName("machine_name").IsUnicode(false).HasMaxLength(128).IsRequired();
        b.Property(x => x.CreatedUtc).HasColumnName("created_utc").IsRequired();
        b.Property(x => x.ExpiresUtc).HasColumnName("expires_utc").IsRequired();
        b.Property(x => x.RevokedUtc).HasColumnName("revoked_utc");

        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("UX_user_sessions_token_hash");
        b.HasIndex(x => x.AccountId).HasDatabaseName("IX_user_sessions_account_id");
        b.HasIndex(x => new { x.AccountId, x.RevokedUtc }).HasDatabaseName("IX_user_sessions_account_revoked");

        b.HasOne(x => x.Account)
            .WithMany(a => a.Sessions)
            .HasForeignKey(x => x.AccountId)
            .HasConstraintName("FK_user_sessions_accounts")
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAdmin(EntityTypeBuilder<Admin> b, bool isSqlServer)
    {
        b.ToTable("admins");
        b.HasKey(x => x.AdminId).HasName("PK_admins");

        b.Property(x => x.AdminId).HasColumnName("admin_id").ValueGeneratedOnAdd();
        b.Property(x => x.FirstName).HasColumnName("first_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.LastName).HasColumnName("last_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.Nic).HasColumnName("nic").IsUnicode(false).HasMaxLength(12);
        b.Property(x => x.Email).HasColumnName("email").IsUnicode(false).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasColumnName("phone").IsUnicode(false).HasMaxLength(10).IsRequired();
        ConfigureRowVersion(b, x => x.RowVersion, isSqlServer);

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_admins_email");
        b.HasIndex(x => x.Nic).IsUnique().HasFilter("nic IS NOT NULL").HasDatabaseName("UX_admins_nic");
    }

    private static void ConfigureTrainer(EntityTypeBuilder<Trainer> b, bool isSqlServer)
    {
        b.ToTable("trainers");
        b.HasKey(x => x.TrainerId).HasName("PK_trainers");

        b.Property(x => x.TrainerId).HasColumnName("trainer_id").ValueGeneratedOnAdd();
        b.Property(x => x.FirstName).HasColumnName("first_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.LastName).HasColumnName("last_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.DateOfBirth).HasColumnName("dob").IsRequired();
        b.Property(x => x.Nic).HasColumnName("nic").IsUnicode(false).HasMaxLength(12);
        b.Property(x => x.Gender).HasColumnName("gender").HasConversion<string>().IsUnicode(false).HasMaxLength(6).IsRequired();
        b.Property(x => x.Email).HasColumnName("email").IsUnicode(false).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasColumnName("phone").IsUnicode(false).HasMaxLength(10).IsRequired();
        b.Property(x => x.Address).HasColumnName("address").IsUnicode(false).HasMaxLength(255).IsRequired();
        b.Property(x => x.Salary).HasColumnName("salary").HasPrecision(12, 2).IsRequired();
        b.Property(x => x.Specialization).HasColumnName("specialization").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.HiredDate).HasColumnName("hired_date").IsRequired();
        ConfigureRowVersion(b, x => x.RowVersion, isSqlServer);

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_trainers_email");
        b.HasIndex(x => x.Nic).IsUnique().HasFilter("nic IS NOT NULL").HasDatabaseName("UX_trainers_nic");
    }

    private static void ConfigureMember(EntityTypeBuilder<Member> b, bool isSqlServer)
    {
        b.ToTable("members");
        b.HasKey(x => x.MemberId).HasName("PK_members");

        b.Property(x => x.MemberId).HasColumnName("member_id").ValueGeneratedOnAdd();
        b.Property(x => x.FirstName).HasColumnName("first_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.LastName).HasColumnName("last_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.DateOfBirth).HasColumnName("dob").IsRequired();
        b.Property(x => x.Nic).HasColumnName("nic").IsUnicode(false).HasMaxLength(12);
        b.Property(x => x.Gender).HasColumnName("gender").HasConversion<string>().IsUnicode(false).HasMaxLength(6).IsRequired();
        b.Property(x => x.Email).HasColumnName("email").IsUnicode(false).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasColumnName("phone").IsUnicode(false).HasMaxLength(10).IsRequired();
        b.Property(x => x.Address).HasColumnName("address").IsUnicode(false).HasMaxLength(255).IsRequired();
        b.Property(x => x.EmergencyContactName).HasColumnName("ec_name").IsUnicode(false).HasMaxLength(100).IsRequired();
        b.Property(x => x.EmergencyContactPhone).HasColumnName("ec_phone").IsUnicode(false).HasMaxLength(10).IsRequired();
        b.Property(x => x.PlanId).HasColumnName("plan_id");
        b.Property(x => x.PlanExpiry).HasColumnName("plan_expiry");
        ConfigureRowVersion(b, x => x.RowVersion, isSqlServer);

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_members_email");
        b.HasIndex(x => x.Nic).IsUnique().HasFilter("nic IS NOT NULL").HasDatabaseName("UX_members_nic");
        b.HasIndex(x => x.PlanExpiry).HasDatabaseName("IX_members_plan_expiry");

        b.HasOne(x => x.Plan)
            .WithMany(p => p.Members)
            .HasForeignKey(x => x.PlanId)
            .HasConstraintName("FK_members_membership_plans")
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureMembershipPlan(EntityTypeBuilder<MembershipPlan> b)
    {
        b.ToTable("membership_plans");
        b.HasKey(x => x.PlanId).HasName("PK_membership_plans");

        b.Property(x => x.PlanId).HasColumnName("plan_id").ValueGeneratedOnAdd();
        b.Property(x => x.TrainerId).HasColumnName("trainer_id").IsRequired();
        b.Property(x => x.PlanName).HasColumnName("plan_name").IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.MonthlyFee).HasColumnName("monthly_fee").HasPrecision(9, 2).IsRequired();

        b.HasIndex(x => x.PlanName).IsUnique().HasDatabaseName("UX_membership_plans_plan_name");

        b.HasOne(x => x.Trainer)
            .WithMany(t => t.MembershipPlans)
            .HasForeignKey(x => x.TrainerId)
            .HasConstraintName("FK_membership_plans_trainers")
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurePlanBenefit(EntityTypeBuilder<PlanBenefit> b)
    {
        b.ToTable("plan_benefits");
        b.HasKey(x => x.BenefitId).HasName("PK_plan_benefits");

        b.Property(x => x.BenefitId).HasColumnName("benefit_id").ValueGeneratedOnAdd();
        b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
        b.Property(x => x.Benefit).HasColumnName("benefit").IsUnicode(false).HasMaxLength(200).IsRequired();

        b.HasIndex(x => x.PlanId).HasDatabaseName("IX_plan_benefits_plan_id");

        b.HasOne(x => x.Plan)
            .WithMany(p => p.Benefits)
            .HasForeignKey(x => x.PlanId)
            .HasConstraintName("FK_plan_benefits_membership_plans")
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureMemberGroup(EntityTypeBuilder<MemberGroup> b)
    {
        b.ToTable("member_groups");
        b.HasKey(x => new { x.MemberId, x.PlanId }).HasName("PK_member_groups");

        b.Property(x => x.MemberId).HasColumnName("member_id");
        b.Property(x => x.PlanId).HasColumnName("plan_id");
        b.Property(x => x.GroupNumber).HasColumnName("group_number").IsRequired();

        b.HasIndex(x => new { x.PlanId, x.GroupNumber }).HasDatabaseName("IX_member_groups_plan_group");

        b.HasOne(x => x.Member)
            .WithMany(m => m.MemberGroups)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_member_groups_members")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Plan)
            .WithMany(p => p.MemberGroups)
            .HasForeignKey(x => x.PlanId)
            .HasConstraintName("FK_member_groups_membership_plans")
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureClassSchedule(EntityTypeBuilder<ClassSchedule> b)
    {
        b.ToTable("class_schedules");
        b.HasKey(x => x.ClassId).HasName("PK_class_schedules");

        b.Property(x => x.ClassId).HasColumnName("class_id").ValueGeneratedOnAdd();
        b.Property(x => x.ClassName).HasColumnName("class_name").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.TrainerId).HasColumnName("trainer_id").IsRequired();
        b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
        b.Property(x => x.GroupNumber).HasColumnName("group_number").IsRequired();
        b.Property(x => x.ClassDate).HasColumnName("class_date").IsRequired();
        b.Property(x => x.StartTime).HasColumnName("start_time").IsRequired();
        b.Property(x => x.EndTime).HasColumnName("end_time").IsRequired();
        b.Property(x => x.IsCanceled).HasColumnName("is_canceled").HasDefaultValue(false).IsRequired();

        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_class_schedules_time_order", "end_time > start_time");
            t.HasCheckConstraint("CK_class_schedules_group_number", "group_number >= 1");
        });

        b.HasIndex(x => new { x.PlanId, x.GroupNumber, x.ClassDate }).HasDatabaseName("IX_class_schedules_plan_group_date");
        b.HasIndex(x => new { x.TrainerId, x.ClassDate }).HasDatabaseName("IX_class_schedules_trainer_date");
        b.HasIndex(x => x.ClassDate).HasDatabaseName("IX_class_schedules_date");

        b.HasOne(x => x.Trainer)
            .WithMany(t => t.ClassSchedules)
            .HasForeignKey(x => x.TrainerId)
            .HasConstraintName("FK_class_schedules_trainers")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Plan)
            .WithMany(p => p.ClassSchedules)
            .HasForeignKey(x => x.PlanId)
            .HasConstraintName("FK_class_schedules_membership_plans")
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureAttendanceRecord(EntityTypeBuilder<AttendanceRecord> b)
    {
        b.ToTable("attendances");
        b.HasKey(x => x.AttendanceId).HasName("PK_attendances");

        b.Property(x => x.AttendanceId).HasColumnName("attendance_id").ValueGeneratedOnAdd();
        b.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        b.Property(x => x.ClassId).HasColumnName("class_id").IsRequired();
        b.Property(x => x.AttendanceDate).HasColumnName("attendance_date").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<byte>().IsRequired();

        b.HasIndex(x => new { x.MemberId, x.ClassId, x.AttendanceDate })
            .IsUnique()
            .HasDatabaseName("UX_attendances_member_class_date");

        b.HasIndex(x => new { x.AttendanceDate, x.Status })
            .HasDatabaseName("IX_attendances_date_status");

        b.HasIndex(x => x.ClassId).HasDatabaseName("IX_attendances_class_id");

        b.HasOne(x => x.Member)
            .WithMany(m => m.AttendanceRecords)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_attendances_members")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.ClassSchedule)
            .WithMany(c => c.AttendanceRecords)
            .HasForeignKey(x => x.ClassId)
            .HasConstraintName("FK_attendances_class_schedules")
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureMemberAssessment(EntityTypeBuilder<MemberAssessment> b, bool isSqlServer)
    {
        b.ToTable("member_assessments");
        b.HasKey(x => x.MemberId).HasName("PK_member_assessments");

        b.Property(x => x.MemberId).HasColumnName("member_id").ValueGeneratedNever();
        b.Property(x => x.HeightCm).HasColumnName("height_cm").IsRequired();
        b.Property(x => x.WeightKg).HasColumnName("weight_kg").IsRequired();
        b.Property(x => x.ActivityLevel).HasColumnName("activity_level").HasConversion<string>().IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.CalorieGoal).HasColumnName("calorie_goal").IsRequired();
        b.Property(x => x.UpdatedUtc).HasColumnName("updated_utc").IsRequired();
        ConfigureRowVersion(b, x => x.RowVersion, isSqlServer);

        b.HasOne(x => x.Member)
            .WithOne(m => m.Assessment)
            .HasForeignKey<MemberAssessment>(x => x.MemberId)
            .HasConstraintName("FK_member_assessments_members")
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureMemberAssessmentHistory(EntityTypeBuilder<MemberAssessmentHistory> b)
    {
        b.ToTable("member_assessment_history");
        b.HasKey(x => x.HistoryId).HasName("PK_member_assessment_history");

        b.Property(x => x.HistoryId).HasColumnName("history_id").ValueGeneratedOnAdd();
        b.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        b.Property(x => x.HeightCm).HasColumnName("height_cm").IsRequired();
        b.Property(x => x.WeightKg).HasColumnName("weight_kg").IsRequired();
        b.Property(x => x.ActivityLevel).HasColumnName("activity_level").HasConversion<string>().IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.CalorieGoal).HasColumnName("calorie_goal").IsRequired();
        b.Property(x => x.RecordedUtc).HasColumnName("recorded_utc").IsRequired();

        b.HasIndex(x => new { x.MemberId, x.RecordedUtc }).HasDatabaseName("IX_member_assessment_history_member_recorded");

        b.HasOne(x => x.Member)
            .WithMany(m => m.AssessmentHistory)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_member_assessment_history_members")
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureInquiry(EntityTypeBuilder<Inquiry> b)
    {
        b.ToTable("inquiries");
        b.HasKey(x => x.InquiryId).HasName("PK_inquiries");

        b.Property(x => x.InquiryId).HasColumnName("inquiry_id").ValueGeneratedOnAdd();
        b.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        b.Property(x => x.RecipientRole).HasColumnName("recipient_role").HasConversion<string>().IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.TrainerId).HasColumnName("trainer_id");
        b.Property(x => x.Subject).HasColumnName("subject").IsUnicode(false).HasMaxLength(120).IsRequired();
        b.Property(x => x.Message).HasColumnName("message").IsUnicode(false).HasMaxLength(1000).IsRequired();
        b.Property(x => x.SubmittedUtc).HasColumnName("submitted_utc").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().IsUnicode(false).HasMaxLength(16).IsRequired();
        b.Property(x => x.ReplyMessage).HasColumnName("reply_message").IsUnicode(false).HasMaxLength(1000);
        b.Property(x => x.RepliedUtc).HasColumnName("replied_utc");

        b.HasIndex(x => new { x.RecipientRole, x.Status, x.SubmittedUtc }).HasDatabaseName("IX_inquiries_recipient_status");
        b.HasIndex(x => x.MemberId).HasDatabaseName("IX_inquiries_member_id");

        b.HasOne(x => x.Member)
            .WithMany(m => m.Inquiries)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_inquiries_members")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Trainer)
            .WithMany(t => t.Inquiries)
            .HasForeignKey(x => x.TrainerId)
            .HasConstraintName("FK_inquiries_trainers")
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureFeedback(EntityTypeBuilder<Feedback> b)
    {
        b.ToTable("feedbacks");
        b.HasKey(x => x.FeedbackId).HasName("PK_feedbacks");

        b.Property(x => x.FeedbackId).HasColumnName("feedback_id").ValueGeneratedOnAdd();
        b.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        b.Property(x => x.TrainerId).HasColumnName("trainer_id").IsRequired();
        b.Property(x => x.Message).HasColumnName("message").IsUnicode(false).HasMaxLength(200).IsRequired();
        b.Property(x => x.SubmittedDate).HasColumnName("submitted_date").IsRequired();

        b.HasIndex(x => new { x.TrainerId, x.SubmittedDate }).HasDatabaseName("IX_feedbacks_trainer_date");

        b.HasOne(x => x.Member)
            .WithMany(m => m.Feedbacks)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_feedbacks_members")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Trainer)
            .WithMany(t => t.Feedbacks)
            .HasForeignKey(x => x.TrainerId)
            .HasConstraintName("FK_feedbacks_trainers")
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurePaymentTransaction(EntityTypeBuilder<PaymentTransaction> b)
    {
        b.ToTable("payment_transactions");
        b.HasKey(x => x.TransactionId).HasName("PK_payment_transactions");

        b.Property(x => x.TransactionId).HasColumnName("transaction_id").ValueGeneratedOnAdd();
        b.Property(x => x.MemberId).HasColumnName("member_id");
        b.Property(x => x.TransactionDate).HasColumnName("transaction_date").IsRequired();
        b.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasConversion<string>().IsUnicode(false).HasMaxLength(24).IsRequired();
        b.Property(x => x.Amount).HasColumnName("amount").HasPrecision(9, 2).IsRequired();
        b.Property(x => x.Remarks).HasColumnName("remarks").IsUnicode(false).HasMaxLength(50).IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().IsUnicode(false).HasMaxLength(12).IsRequired();

        b.HasIndex(x => new { x.MemberId, x.TransactionDate, x.TransactionId })
            .HasDatabaseName("IX_payment_transactions_member_date");
        b.HasIndex(x => new { x.TransactionDate, x.Status })
            .HasDatabaseName("IX_payment_transactions_date_status");

        b.HasOne(x => x.Member)
            .WithMany(m => m.Transactions)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_payment_transactions_members")
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigurePlanPurchase(EntityTypeBuilder<PlanPurchase> b)
    {
        b.ToTable("plan_purchases");
        b.HasKey(x => x.PurchaseId).HasName("PK_plan_purchases");

        b.Property(x => x.PurchaseId).HasColumnName("purchase_id").ValueGeneratedOnAdd();
        b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
        b.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        b.Property(x => x.TransactionId).HasColumnName("transaction_id").IsRequired();
        b.Property(x => x.ExpirationDate).HasColumnName("expiration_date").IsRequired();

        b.HasIndex(x => new { x.MemberId, x.ExpirationDate }).HasDatabaseName("IX_plan_purchases_member_expiration");

        b.HasOne(x => x.Plan)
            .WithMany(p => p.PlanPurchases)
            .HasForeignKey(x => x.PlanId)
            .HasConstraintName("FK_plan_purchases_membership_plans")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Member)
            .WithMany(m => m.PlanPurchases)
            .HasForeignKey(x => x.MemberId)
            .HasConstraintName("FK_plan_purchases_members")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Transaction)
            .WithMany(t => t.PlanPurchases)
            .HasForeignKey(x => x.TransactionId)
            .HasConstraintName("FK_plan_purchases_payment_transactions")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
