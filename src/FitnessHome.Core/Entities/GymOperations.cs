using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Entities;

public sealed class MembershipPlan
{
    public int PlanId { get; set; }
    public int TrainerId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public decimal MonthlyFee { get; set; }

    public Trainer? Trainer { get; set; }
    public ICollection<PlanBenefit> Benefits { get; set; } = [];
    public ICollection<Member> Members { get; set; } = [];
    public ICollection<MemberGroup> MemberGroups { get; set; } = [];
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = [];
    public ICollection<PlanPurchase> PlanPurchases { get; set; } = [];
}

public sealed class PlanBenefit
{
    public int BenefitId { get; set; }
    public int PlanId { get; set; }
    public string Benefit { get; set; } = string.Empty;

    public MembershipPlan? Plan { get; set; }
}

public sealed class MemberGroup
{
    public int MemberId { get; set; }
    public int PlanId { get; set; }
    public int GroupNumber { get; set; }

    public Member? Member { get; set; }
    public MembershipPlan? Plan { get; set; }
}

public sealed class ClassSchedule
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int TrainerId { get; set; }
    public int PlanId { get; set; }
    public int GroupNumber { get; set; }
    public DateOnly ClassDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsCanceled { get; set; }

    public Trainer? Trainer { get; set; }
    public MembershipPlan? Plan { get; set; }
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
}

public sealed class AttendanceRecord
{
    public int AttendanceId { get; set; }
    public int MemberId { get; set; }
    public int ClassId { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }

    public Member? Member { get; set; }
    public ClassSchedule? ClassSchedule { get; set; }
}

public sealed class MemberAssessment
{
    public int MemberId { get; set; }
    public short HeightCm { get; set; }
    public short WeightKg { get; set; }
    public ActivityLevel ActivityLevel { get; set; }
    public short CalorieGoal { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public byte[] RowVersion { get; set; } = new byte[8];

    public Member? Member { get; set; }
}

public sealed class Feedback
{
    public int FeedbackId { get; set; }
    public int MemberId { get; set; }
    public int TrainerId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateOnly SubmittedDate { get; set; }

    public Member? Member { get; set; }
    public Trainer? Trainer { get; set; }
}

public sealed class PaymentTransaction
{
    public int TransactionId { get; set; }
    public int? MemberId { get; set; }
    public DateOnly TransactionDate { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public string Remarks { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }

    public Member? Member { get; set; }
    public ICollection<PlanPurchase> PlanPurchases { get; set; } = [];
}

public sealed class PlanPurchase
{
    public int PurchaseId { get; set; }
    public int PlanId { get; set; }
    public int MemberId { get; set; }
    public int TransactionId { get; set; }
    public DateOnly ExpirationDate { get; set; }

    public MembershipPlan? Plan { get; set; }
    public Member? Member { get; set; }
    public PaymentTransaction? Transaction { get; set; }
}

public sealed class Inquiry
{
    public int InquiryId { get; set; }
    public int MemberId { get; set; }
    public InquiryRecipientRole RecipientRole { get; set; }
    public int? TrainerId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SubmittedUtc { get; set; }
    public InquiryStatus Status { get; set; } = InquiryStatus.Open;
    public string? ReplyMessage { get; set; }
    public DateTime? RepliedUtc { get; set; }

    public Member? Member { get; set; }
    public Trainer? Trainer { get; set; }
}

public sealed class MemberAssessmentHistory
{
    public long HistoryId { get; set; }
    public int MemberId { get; set; }
    public short HeightCm { get; set; }
    public short WeightKg { get; set; }
    public ActivityLevel ActivityLevel { get; set; }
    public short CalorieGoal { get; set; }
    public DateTime RecordedUtc { get; set; }

    public Member? Member { get; set; }
}
