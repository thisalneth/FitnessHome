using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Entities;

public sealed class Account
{
    public int AccountId { get; set; }
    public UserRole Role { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public ICollection<UserSession> Sessions { get; set; } = [];
}

public sealed class UserSession
{
    public long SessionId { get; set; }
    public int AccountId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }

    public Account? Account { get; set; }
}

public sealed class Admin
{
    public int AdminId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Nic { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = new byte[8];
}

public sealed class Trainer
{
    public int TrainerId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string? Nic { get; set; }
    public Gender Gender { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public DateOnly HiredDate { get; set; }
    public byte[] RowVersion { get; set; } = new byte[8];

    public ICollection<MembershipPlan> MembershipPlans { get; set; } = [];
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = [];
    public ICollection<Feedback> Feedbacks { get; set; } = [];
    public ICollection<Inquiry> Inquiries { get; set; } = [];
}

public sealed class Member
{
    public int MemberId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string? Nic { get; set; }
    public Gender Gender { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string EmergencyContactName { get; set; } = string.Empty;
    public string EmergencyContactPhone { get; set; } = string.Empty;
    public int? PlanId { get; set; }
    public DateOnly? PlanExpiry { get; set; }
    public byte[] RowVersion { get; set; } = new byte[8];

    public MembershipPlan? Plan { get; set; }
    public MemberAssessment? Assessment { get; set; }
    public ICollection<MemberAssessmentHistory> AssessmentHistory { get; set; } = [];
    public ICollection<MemberGroup> MemberGroups { get; set; } = [];
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<Feedback> Feedbacks { get; set; } = [];
    public ICollection<Inquiry> Inquiries { get; set; } = [];
    public ICollection<PaymentTransaction> Transactions { get; set; } = [];
    public ICollection<PlanPurchase> PlanPurchases { get; set; } = [];
}
