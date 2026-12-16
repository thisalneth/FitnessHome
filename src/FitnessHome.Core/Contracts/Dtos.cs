using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Contracts;

public sealed record AuthenticatedUser(
    int AccountId,
    int ProfileId,
    UserRole Role,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? Nic,
    Gender? Gender = null,
    DateOnly? DateOfBirth = null,
    string? Address = null,
    string? EmergencyContactName = null,
    string? EmergencyContactPhone = null,
    int? PlanId = null,
    DateOnly? PlanExpiry = null,
    decimal? Salary = null,
    string? Specialization = null,
    DateOnly? HiredDate = null);

public sealed record AuthResult(
    bool Succeeded,
    LoginFailureReason FailureReason,
    AuthenticatedUser? User = null)
{
    public static AuthResult Success(AuthenticatedUser user) => new(true, LoginFailureReason.None, user);
    public static AuthResult Fail(LoginFailureReason reason) => new(false, reason);
}

public sealed record CardPaymentDetails(
    string CardHolder,
    string CardNumber,
    string Cvc,
    string ExpiryMonth,
    string ExpiryYear);

/// <summary>
/// A simulated test card that local testers can use to complete registration or renewal payments.
/// </summary>
public sealed record DemoCard(PaymentMethod Brand, CardPaymentDetails Details);

public sealed record PaymentGatewayResult(bool Succeeded, PaymentStatus Status);

public sealed record RegistrationRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string? Nic,
    Gender Gender,
    string Email,
    string Phone,
    string Address,
    string Password,
    string EmergencyContactName,
    string EmergencyContactPhone,
    int PlanId,
    PaymentMethod PaymentMethod,
    decimal Amount,
    CardPaymentDetails? CardDetails = null);

public sealed record RegistrationResult(
    bool Succeeded,
    bool PaymentFailed,
    RegistrationConflict Conflict,
    int TransactionId,
    AuthenticatedUser? User = null);

public sealed record ProfileUpdateRequest(
    string Phone,
    string Address,
    string EmergencyContactName,
    string EmergencyContactPhone,
    string? NewPassword,
    string? CurrentPassword = null);

public sealed record StaffProfileUpdateRequest(
    string FirstName,
    string LastName,
    string Phone,
    string? Address = null,
    string? Specialization = null,
    string? CurrentPassword = null,
    string? NewPassword = null);

public sealed record MembershipPlanDto(
    int PlanId,
    int TrainerId,
    string PlanName,
    decimal MonthlyFee,
    IReadOnlyList<string> Benefits);

public sealed record MemberPlanSummaryDto(
    int? PlanId,
    string PlanName,
    decimal MonthlyFee,
    DateOnly? PlanExpiry,
    int? GroupNumber,
    int RemainingDays);

public sealed record PlanPurchaseResult(
    bool Succeeded,
    PaymentStatus Status,
    int TransactionId,
    AuthenticatedUser? UpdatedUser = null);

public sealed record MemberScheduleItemDto(
    int ClassId,
    string ClassName,
    int TrainerId,
    string TrainerFullName,
    DateTime ClassStart,
    DateTime ClassEnd,
    AttendanceStatus? AttendanceStatus);

public sealed record StaffScheduleItemDto(
    int ClassId,
    string ClassName,
    int TrainerId,
    int GroupNumber,
    DateTime ClassStart,
    DateTime ClassEnd,
    int StudentCount,
    ClassStatus Status,
    int PlanId = 0,
    string PlanName = "",
    string TrainerFullName = "",
    bool IsCanceled = false);

public sealed record PlanGroupOptionDto(
    int PlanId,
    string PlanName,
    int GroupNumber,
    int MemberCount);

public sealed record CreateClassRequest(
    string ClassName,
    int TrainerId,
    int PlanId,
    int GroupNumber,
    DateOnly ClassDate,
    TimeOnly StartTime,
    TimeOnly EndTime);

public sealed record ClassRosterMemberDto(
    int MemberId,
    string MemberFullName,
    AttendanceStatus? AttendanceStatus);

public sealed record TrainerFeedbackDto(
    int FeedbackId,
    int MemberId,
    string MemberDisplayName,
    string Message,
    DateOnly SubmittedDate);

public sealed record MemberAssessmentDto(
    int MemberId,
    string MemberFullName,
    DateOnly DateOfBirth,
    Gender Gender,
    short? HeightCm,
    short? WeightKg,
    ActivityLevel ActivityLevel,
    short? CalorieGoal,
    string PlanName = "No Plan",
    DateTime? UpdatedUtc = null,
    short? PreviousWeightKg = null,
    double? PreviousBodyFatPercentage = null);

public sealed record TransactionDto(
    int TransactionId,
    DateOnly TransactionDate,
    PaymentMethod PaymentMethod,
    decimal Amount,
    string Remarks,
    PaymentStatus Status)
{
    public string Reference => $"{PaymentMethod.ToString().ToUpperInvariant()}_{TransactionId}";
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageIndex,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageIndex > 0;
    public bool HasNextPage => (PageIndex + 1) * PageSize < TotalCount;
}

public sealed record DatabaseHealthResult(
    bool CanConnect,
    IReadOnlyList<string> PendingMigrations,
    string? ErrorMessage = null,
    bool IsEmpty = false)
{
    public bool IsReady => CanConnect && PendingMigrations.Count == 0 && !IsEmpty;
}

public sealed record InquiryDto(
    int InquiryId,
    int MemberId,
    string MemberDisplayName,
    InquiryRecipientRole RecipientRole,
    int? TrainerId,
    string RecipientDisplayName,
    string Subject,
    string Message,
    DateTime SubmittedUtc,
    InquiryStatus Status,
    string? ReplyMessage,
    DateTime? RepliedUtc);

public sealed record CreateInquiryRequest(
    int MemberId,
    InquiryRecipientRole RecipientRole,
    int? PlanId,
    string Subject,
    string Message);

public sealed record AdminDashboardSummaryDto(
    int DailyAttendanceCount,
    decimal MonthlyRevenue,
    int ActiveMembersCount,
    int ExpiringSoonCount,
    int PendingCashPaymentsCount,
    int OpenInquiriesCount);

public sealed record AdminMemberRowDto(
    int MemberId,
    int AccountId,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? Nic,
    Gender Gender,
    DateOnly DateOfBirth,
    string Address,
    string EmergencyContactName,
    string EmergencyContactPhone,
    int? PlanId,
    string PlanName,
    int? GroupNumber,
    DateOnly? PlanExpiry,
    bool IsActive);

public sealed record AdminCreateMemberRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string? Nic,
    Gender Gender,
    string Email,
    string Phone,
    string Address,
    string EmergencyContactName,
    string EmergencyContactPhone,
    int PlanId,
    string Password);

public sealed record AdminUpdateMemberRequest(
    int MemberId,
    string FirstName,
    string LastName,
    string Phone,
    string? Nic,
    string Address,
    string EmergencyContactName,
    string EmergencyContactPhone,
    int? PlanId,
    DateOnly? PlanExpiry);

public sealed record AdminTrainerRowDto(
    int TrainerId,
    int AccountId,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? Nic,
    Gender Gender,
    DateOnly DateOfBirth,
    string Address,
    decimal Salary,
    string Specialization,
    DateOnly HiredDate,
    int AssignedPlansCount,
    bool IsActive);

public sealed record AdminCreateTrainerRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string? Nic,
    Gender Gender,
    string Email,
    string Phone,
    string Address,
    decimal Salary,
    string Specialization,
    DateOnly HiredDate,
    string Password);

public sealed record AdminUpdateTrainerRequest(
    int TrainerId,
    string FirstName,
    string LastName,
    string Phone,
    string? Nic,
    string Address,
    decimal Salary,
    string Specialization);

public sealed record SaveMembershipPlanRequest(
    int? PlanId,
    int TrainerId,
    string PlanName,
    decimal MonthlyFee,
    IReadOnlyList<string> Benefits);

public sealed record AdminTransactionRowDto(
    int TransactionId,
    int? MemberId,
    string MemberDisplayName,
    DateOnly TransactionDate,
    PaymentMethod PaymentMethod,
    decimal Amount,
    string Remarks,
    PaymentStatus Status)
{
    public string Reference => $"{PaymentMethod.ToString().ToUpperInvariant()}_{TransactionId}";
}
