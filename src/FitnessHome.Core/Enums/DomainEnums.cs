namespace FitnessHome.Core.Enums;

public enum UserRole
{
    Administrator,
    Trainer,
    Member
}

public enum Gender
{
    Male,
    Female
}

public enum ActivityLevel
{
    NotSpecified = 0,
    Sedentary = 1,
    LightlyActive = 2,
    ModeratelyActive = 3,
    VeryActive = 4,
    SuperActive = 5
}

public enum PaymentMethod
{
    Visa,
    MasterCard,
    Cash
}

public enum PaymentStatus
{
    Pending,
    Success,
    Failed
}

public enum AttendanceStatus : byte
{
    Absent = 0,
    Attended = 1
}

public enum ClassStatus
{
    NotStarted,
    InProgress,
    Finished,
    Canceled
}

public enum LoginFailureReason
{
    None,
    InvalidCredentials,
    AccountLocked,
    AccountDisabled,
    DatabaseUnavailable
}

public enum PasswordVerificationStatus
{
    Failed,
    Success,
    SuccessRehashNeeded
}

public enum RegistrationConflict
{
    None,
    DuplicateEmail,
    DuplicateNic,
    DuplicateEmailAndNic
}

public enum DatabaseProvider
{
    SqlServer,
    Sqlite
}

public enum DatabaseAuthMode
{
    Windows,
    Sql
}

public enum InquiryStatus
{
    Open = 0,
    Resolved = 1
}

public enum InquiryRecipientRole
{
    Trainer = 0,
    Administrator = 1
}
