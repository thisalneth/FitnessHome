using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Contracts;

public interface IUserSessionContext
{
    AuthenticatedUser? CurrentUser { get; }
    int? CurrentAccountId { get; }
    void SetSession(AuthenticatedUser user);
    void Clear();
}

public interface IPasswordHasher
{
    string Hash(string password);
    PasswordVerificationStatus Verify(string password, string storedHash);
}

public interface ISecretProtector
{
    byte[] ProtectCurrentUser(byte[] plaintext);
    byte[] UnprotectCurrentUser(byte[] protectedBytes);
    byte[] ProtectLocalMachine(byte[] plaintext);
    byte[] UnprotectLocalMachine(byte[] protectedBytes);
}

public interface ISessionStore
{
    Task SaveTokenAsync(string token, DateTime expiresUtc, CancellationToken ct = default);
    Task<string?> LoadTokenAsync(CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string email, string password, bool persistSession = true, CancellationToken ct = default);
    Task<AuthenticatedUser?> TryRestoreSessionAsync(CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
    Task<RegistrationConflict> CheckRegistrationAvailabilityAsync(string email, string? nic, CancellationToken ct = default);
    Task<RegistrationResult> RegisterMemberAsync(RegistrationRequest request, CancellationToken ct = default);
}

public interface IMemberService
{
    Task<AuthenticatedUser> GetProfileByMemberIdAsync(int memberId, CancellationToken ct = default);
    Task<AuthenticatedUser> UpdateProfileAsync(int memberId, ProfileUpdateRequest request, CancellationToken ct = default);
    Task<MemberPlanSummaryDto> GetCurrentPlanSummaryAsync(int memberId, CancellationToken ct = default);
}

public interface IMembershipService
{
    Task<IReadOnlyList<MembershipPlanDto>> GetAllPlansAsync(CancellationToken ct = default);
    Task<MembershipPlanDto?> GetPlanByIdAsync(int planId, CancellationToken ct = default);
    Task<PlanPurchaseResult> PurchaseAndAssignPlanAsync(
        int memberId,
        int planId,
        PaymentMethod paymentMethod,
        CardPaymentDetails? cardDetails = null,
        CancellationToken ct = default);
    Task<MembershipPlanDto> SavePlanAsync(SaveMembershipPlanRequest request, CancellationToken ct = default);
    Task DeletePlanAsync(int planId, CancellationToken ct = default);
    void InvalidateCatalogCache();
}

public interface IScheduleService
{
    Task<IReadOnlyList<MemberScheduleItemDto>> GetMemberScheduleForDateAsync(
        int memberId,
        int? planId,
        DateOnly date,
        CancellationToken ct = default);

    Task<IReadOnlyList<StaffScheduleItemDto>> GetTrainerScheduleForDateAsync(
        int trainerId,
        DateOnly date,
        CancellationToken ct = default);

    Task<IReadOnlyList<StaffScheduleItemDto>> GetAllScheduleForDateAsync(
        DateOnly date,
        CancellationToken ct = default);

    Task<IReadOnlyList<PlanGroupOptionDto>> GetTrainerPlanGroupsAsync(
        int trainerId,
        CancellationToken ct = default);

    Task<int> CreateClassAsync(
        CreateClassRequest request,
        CancellationToken ct = default);

    Task CancelClassAsync(
        int classId,
        int? requestingTrainerId = null,
        CancellationToken ct = default);

    Task DeleteClassAsync(
        int classId,
        int? requestingTrainerId = null,
        CancellationToken ct = default);
}

public interface IAttendanceService
{
    Task MarkAttendanceAsync(int memberId, int classId, DateOnly date, AttendanceStatus status, CancellationToken ct = default);
    Task<int> CountDailyAttendanceAsync(DateOnly date, CancellationToken ct = default);
    Task<IReadOnlyList<ClassRosterMemberDto>> GetClassRosterAsync(int classId, DateOnly date, CancellationToken ct = default);
    Task MarkClassRosterAsync(int classId, DateOnly date, IReadOnlyDictionary<int, AttendanceStatus> statuses, CancellationToken ct = default);
}

public interface IAssessmentService
{
    Task<MemberAssessmentDto> GetByMemberIdAsync(int memberId, CancellationToken ct = default);
    Task UpsertAsync(int memberId, short heightCm, short weightKg, ActivityLevel activityLevel, short calorieGoal, CancellationToken ct = default);
}

public interface IFeedbackService
{
    Task SubmitFeedbackAsync(int memberId, int planId, string message, CancellationToken ct = default);
    Task<IReadOnlyList<TrainerFeedbackDto>> GetLatestForTrainerAsync(int trainerId, int take = 2, CancellationToken ct = default);
    Task<PagedResult<TrainerFeedbackDto>> GetTrainerFeedbackPageAsync(int trainerId, int pageIndex, int pageSize = 10, CancellationToken ct = default);
}

public interface IInquiryService
{
    Task<int> SubmitAsync(CreateInquiryRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<InquiryDto>> GetForMemberAsync(int memberId, CancellationToken ct = default);
    Task<IReadOnlyList<InquiryDto>> GetForTrainerAsync(int trainerId, CancellationToken ct = default);
    Task<IReadOnlyList<InquiryDto>> GetForAdminAsync(CancellationToken ct = default);
    Task ReplyAndResolveAsync(int inquiryId, string replyMessage, CancellationToken ct = default);
    Task<int> CountResolvedRepliesForMemberAsync(int memberId, CancellationToken ct = default);
}

public interface IStaffProfileService
{
    Task<AuthenticatedUser> UpdateTrainerProfileAsync(int trainerId, StaffProfileUpdateRequest request, CancellationToken ct = default);
    Task<AuthenticatedUser> UpdateAdminProfileAsync(int adminId, StaffProfileUpdateRequest request, CancellationToken ct = default);
}

public interface IAdminService
{
    Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(DateOnly date, CancellationToken ct = default);
    Task<PagedResult<AdminMemberRowDto>> GetMembersPageAsync(string? search, int pageIndex, int pageSize = 12, CancellationToken ct = default);
    Task<int> CreateMemberAsync(AdminCreateMemberRequest request, CancellationToken ct = default);
    Task UpdateMemberAsync(AdminUpdateMemberRequest request, CancellationToken ct = default);
    Task SetAccountActiveAsync(int accountId, bool isActive, CancellationToken ct = default);
    Task ResetAccountPasswordAsync(int accountId, string newPassword, CancellationToken ct = default);
    Task<PagedResult<AdminTrainerRowDto>> GetTrainersPageAsync(string? search, int pageIndex, int pageSize = 12, CancellationToken ct = default);
    Task<int> CreateTrainerAsync(AdminCreateTrainerRequest request, CancellationToken ct = default);
    Task UpdateTrainerAsync(AdminUpdateTrainerRequest request, CancellationToken ct = default);
    Task<PagedResult<AdminTransactionRowDto>> GetTransactionsPageAsync(PaymentStatus? statusFilter, int pageIndex, int pageSize = 12, CancellationToken ct = default);
    Task SettleCashPaymentAsync(int transactionId, PaymentStatus newStatus, CancellationToken ct = default);
}

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ProcessCardPaymentAsync(CardPaymentDetails cardDetails, decimal amount, PaymentMethod expectedMethod = PaymentMethod.Visa, CancellationToken ct = default);
}

/// <summary>
/// Lists the simulated test cards a tester can pick on payment screens.
/// Returns an empty list when simulated cards are turned off, such as on production workstations.
/// </summary>
public interface IDemoCardCatalog
{
    IReadOnlyList<DemoCard> GetAvailableCards();
}

public interface IPaymentService
{
    Task<PagedResult<TransactionDto>> GetMemberTransactionsPageAsync(int memberId, int pageIndex, int pageSize = 12, CancellationToken ct = default);
    Task<decimal> GetMonthlyRevenueTotalAsync(int year, int month, CancellationToken ct = default);
}

public interface IDatabaseInitializer
{
    Task<DatabaseHealthResult> CheckHealthAsync(CancellationToken ct = default);
    Task MigrateAsync(CancellationToken ct = default);
    Task SeedPlansAsync(CancellationToken ct = default);
    Task SeedDemoDataAsync(CancellationToken ct = default);
    Task BootstrapAdminAsync(string firstName, string lastName, string email, string phone, string? nic, string password, CancellationToken ct = default);
    Task<int> BootstrapTrainerAsync(
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        string? nic,
        Gender gender,
        string email,
        string phone,
        string address,
        decimal salary,
        string specialization,
        DateOnly hiredDate,
        string password,
        CancellationToken ct = default);
}
