using System.Data;
using System.Data.Common;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Entities;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionStore _sessionStore;
    private readonly IUserSessionContext _sessionContext;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IOptionsMonitor<PaymentOptions> _paymentOptions;
    private readonly ILogger<AuthService> _logger;
    private readonly Lazy<string> _dummyHash;

    public AuthService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        ISessionStore sessionStore,
        IUserSessionContext sessionContext,
        IPaymentGateway paymentGateway,
        IOptionsMonitor<PaymentOptions> paymentOptions,
        ILogger<AuthService> logger)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _sessionStore = sessionStore;
        _sessionContext = sessionContext;
        _paymentGateway = paymentGateway;
        _paymentOptions = paymentOptions;
        _logger = logger;
        _dummyHash = new Lazy<string>(() => _passwordHasher.Hash("DummyTimingGuard!2026"));
    }

    public async Task<AuthResult> LoginAsync(
        string email,
        string password,
        bool persistSession = true,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return AuthResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        DateTime utcNow = DateTime.UtcNow;

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            Account? account = await db.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Email == normalizedEmail, ct)
                .ConfigureAwait(false);

            if (account is null)
            {
                // Run constant-work verification so unknown emails match valid-email latency.
                _ = _passwordHasher.Verify(password, _dummyHash.Value);
                return AuthResult.Fail(LoginFailureReason.InvalidCredentials);
            }

            if (!account.IsActive)
            {
                _logger.LogWarning("Blocked sign-in attempt for deactivated AccountId={AccountId}.", account.AccountId);
                return AuthResult.Fail(LoginFailureReason.AccountDisabled);
            }

            if (account.LockoutEndUtc.HasValue && account.LockoutEndUtc.Value > utcNow)
            {
                _logger.LogWarning("Blocked sign-in attempt for locked AccountId={AccountId} until {LockoutEndUtc}.", account.AccountId, account.LockoutEndUtc.Value);
                return AuthResult.Fail(LoginFailureReason.AccountLocked);
            }

            PasswordVerificationStatus verifyStatus = _passwordHasher.Verify(password, account.PasswordHash);
            if (verifyStatus == PasswordVerificationStatus.Failed)
            {
                int nextAttempts = account.FailedLoginAttempts + 1;
                DateTime? lockoutUntil = nextAttempts >= MaxFailedLoginAttempts
                    ? utcNow.Add(LockoutDuration)
                    : null;

                await db.Accounts
                    .Where(a => a.AccountId == account.AccountId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.FailedLoginAttempts, lockoutUntil.HasValue ? 0 : nextAttempts)
                        .SetProperty(a => a.LockoutEndUtc, lockoutUntil), ct)
                    .ConfigureAwait(false);

                return lockoutUntil.HasValue
                    ? AuthResult.Fail(LoginFailureReason.AccountLocked)
                    : AuthResult.Fail(LoginFailureReason.InvalidCredentials);
            }

            if (verifyStatus == PasswordVerificationStatus.SuccessRehashNeeded
                || account.FailedLoginAttempts > 0
                || account.LockoutEndUtc.HasValue)
            {
                string targetHash = verifyStatus == PasswordVerificationStatus.SuccessRehashNeeded
                    ? _passwordHasher.Hash(password)
                    : account.PasswordHash;

                await db.Accounts
                    .Where(a => a.AccountId == account.AccountId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.PasswordHash, targetHash)
                        .SetProperty(a => a.FailedLoginAttempts, 0)
                        .SetProperty(a => a.LockoutEndUtc, (DateTime?)null), ct)
                    .ConfigureAwait(false);
            }

            AuthenticatedUser? user = await UserProfileLoader.LoadProfileAsync(db, account, ct).ConfigureAwait(false);
            if (user is null)
            {
                _logger.LogError("Account {AccountId} ({Role}) has no matching profile record.", account.AccountId, account.Role);
                return AuthResult.Fail(LoginFailureReason.InvalidCredentials);
            }

            if (persistSession)
            {
                await CreateAndPersistSessionAsync(db, account.AccountId, ct).ConfigureAwait(false);
            }

            _sessionContext.SetSession(user);
            _logger.LogInformation("User signed in: AccountId={AccountId}, Role={Role}.", user.AccountId, user.Role);
            return AuthResult.Success(user);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error during login for {Email}.", normalizedEmail);
            return AuthResult.Fail(LoginFailureReason.DatabaseUnavailable);
        }
    }

    public async Task<AuthenticatedUser?> TryRestoreSessionAsync(CancellationToken ct = default)
    {
        string? rawToken = await _sessionStore.LoadTokenAsync(ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        string tokenHash = LocalSessionStore.ComputeTokenHash(rawToken);
        DateTime utcNow = DateTime.UtcNow;

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var sessionRow = await db.UserSessions
                .AsNoTracking()
                .Where(s => s.TokenHash == tokenHash && s.RevokedUtc == null && s.ExpiresUtc > utcNow)
                .Select(s => new { s.SessionId, s.Account })
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (sessionRow?.Account is null || !sessionRow.Account.IsActive)
            {
                await _sessionStore.ClearAsync(ct).ConfigureAwait(false);
                return null;
            }

            AuthenticatedUser? user = await UserProfileLoader.LoadProfileAsync(db, sessionRow.Account, ct).ConfigureAwait(false);
            if (user is null)
            {
                await _sessionStore.ClearAsync(ct).ConfigureAwait(false);
                return null;
            }

            _sessionContext.SetSession(user);
            _logger.LogInformation("Restored persisted session for AccountId={AccountId}, Role={Role}.", user.AccountId, user.Role);
            return user;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error while validating persisted session.");
            throw new DatabaseUnavailableException("Unable to verify saved session against database.", ex);
        }
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        string? rawToken = await _sessionStore.LoadTokenAsync(ct).ConfigureAwait(false);
        int? accountId = _sessionContext.CurrentAccountId;
        DateTime utcNow = DateTime.UtcNow;

        try
        {
            if (!string.IsNullOrWhiteSpace(rawToken))
            {
                string tokenHash = LocalSessionStore.ComputeTokenHash(rawToken);
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await db.UserSessions
                    .Where(s => s.TokenHash == tokenHash && s.RevokedUtc == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct)
                    .ConfigureAwait(false);
            }
        }
        catch (DbException ex)
        {
            _logger.LogWarning(ex, "Unable to revoke DB session during logout for AccountId={AccountId}.", accountId);
        }
        finally
        {
            await _sessionStore.ClearAsync(ct).ConfigureAwait(false);
            _sessionContext.Clear();
            _logger.LogInformation("Signed out AccountId={AccountId}.", accountId);
        }
    }

    public async Task<RegistrationConflict> CheckRegistrationAvailabilityAsync(
        string email,
        string? nic,
        CancellationToken ct = default)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(nic) ? null : nic.Trim();

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            return await CheckConflictsInternalAsync(db, normalizedEmail, normalizedNic, ct).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error checking registration availability.");
            throw new DatabaseUnavailableException("Unable to check registration availability.", ex);
        }
    }

    public async Task<RegistrationResult> RegisterMemberAsync(RegistrationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        PasswordPolicyEvaluation pwEval = PasswordPolicy.Evaluate(request.Password);
        if (!pwEval.IsValidForSingleInput)
        {
            throw new ValidationException(
                $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} characters and contain uppercase, lowercase, and a digit.");
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        string? normalizedNic = string.IsNullOrWhiteSpace(request.Nic) ? null : request.Nic.Trim();

        // Pre-validate conflicts and compute authoritative fee before charging any card.
        decimal authoritativeAmount;
        try
        {
            await using FitnessHomeDbContext preCheckDb = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            RegistrationConflict preConflict = await CheckConflictsInternalAsync(preCheckDb, normalizedEmail, normalizedNic, ct)
                .ConfigureAwait(false);
            if (preConflict != RegistrationConflict.None)
            {
                return new RegistrationResult(false, PaymentFailed: false, preConflict, 0);
            }

            decimal? planFee = await preCheckDb.MembershipPlans
                .AsNoTracking()
                .Where(p => p.PlanId == request.PlanId)
                .Select(p => (decimal?)p.MonthlyFee)
                .FirstOrDefaultAsync(ct)
                .ConfigureAwait(false);

            if (planFee is null)
            {
                throw new EntityNotFoundException($"Membership plan {request.PlanId} was not found.");
            }

            authoritativeAmount = planFee.Value + _paymentOptions.CurrentValue.AdmissionFeeLkr;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error during registration pre-check for {Email}.", normalizedEmail);
            throw new DatabaseUnavailableException("Failed to validate member registration.", ex);
        }

        PaymentStatus paymentStatus;
        if (request.PaymentMethod == PaymentMethod.Cash)
        {
            paymentStatus = PaymentStatus.Pending;
        }
        else
        {
            if (request.CardDetails is null)
            {
                return new RegistrationResult(false, PaymentFailed: true, RegistrationConflict.None, 0);
            }

            PaymentGatewayResult gatewayResult = await _paymentGateway
                .ProcessCardPaymentAsync(request.CardDetails, authoritativeAmount, request.PaymentMethod, ct)
                .ConfigureAwait(false);

            if (!gatewayResult.Succeeded)
            {
                return new RegistrationResult(false, PaymentFailed: true, RegistrationConflict.None, 0);
            }

            paymentStatus = gatewayResult.Status;
        }

        // Compute Argon2id hash before opening the Serializable DB transaction.
        string passwordHash = _passwordHasher.Hash(request.Password);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly planExpiry = today.AddMonths(1);

        try
        {
            await using FitnessHomeDbContext strategyHost = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            return await strategyHost.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);

                RegistrationConflict conflict = await CheckConflictsInternalAsync(db, normalizedEmail, normalizedNic, ct)
                    .ConfigureAwait(false);
                if (conflict != RegistrationConflict.None)
                {
                    return new RegistrationResult(false, PaymentFailed: false, conflict, 0);
                }

                Member member = new()
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    DateOfBirth = request.DateOfBirth,
                    Nic = normalizedNic,
                    Gender = request.Gender,
                    Email = normalizedEmail,
                    Phone = request.Phone.Trim(),
                    Address = request.Address.Trim(),
                    EmergencyContactName = request.EmergencyContactName.Trim(),
                    EmergencyContactPhone = request.EmergencyContactPhone.Trim(),
                    PlanId = request.PlanId,
                    PlanExpiry = planExpiry
                };
                db.Members.Add(member);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                Account account = new()
                {
                    Role = UserRole.Member,
                    Email = normalizedEmail,
                    PasswordHash = passwordHash,
                    CreatedUtc = DateTime.UtcNow,
                    IsActive = true
                };
                db.Accounts.Add(account);

                await GroupAllocator.AssignMemberToGroupAsync(db, member.MemberId, request.PlanId, ct).ConfigureAwait(false);

                PaymentTransaction paymentTx = new()
                {
                    MemberId = member.MemberId,
                    TransactionDate = today,
                    PaymentMethod = request.PaymentMethod,
                    Amount = authoritativeAmount,
                    Remarks = "Registration",
                    Status = paymentStatus
                };
                db.PaymentTransactions.Add(paymentTx);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                db.PlanPurchases.Add(new PlanPurchase
                {
                    PlanId = request.PlanId,
                    MemberId = member.MemberId,
                    TransactionId = paymentTx.TransactionId,
                    ExpirationDate = planExpiry
                });
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                string rawToken = await CreateSessionRowAsync(db, account.AccountId, ct).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);

                await _sessionStore.SaveTokenAsync(rawToken, DateTime.UtcNow.Add(SessionLifetime), ct).ConfigureAwait(false);

                AuthenticatedUser authenticatedUser = UserProfileLoader.ToMemberAuthenticatedUser(account.AccountId, member);
                _sessionContext.SetSession(authenticatedUser);

                _logger.LogInformation(
                    "Registered MemberId={MemberId}, AccountId={AccountId}, PlanId={PlanId}, TransactionId={TransactionId}.",
                    member.MemberId, account.AccountId, request.PlanId, paymentTx.TransactionId);

                return new RegistrationResult(
                    Succeeded: true,
                    PaymentFailed: false,
                    RegistrationConflict.None,
                    paymentTx.TransactionId,
                    authenticatedUser);
            }).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error during member registration for {Email}.", normalizedEmail);
            throw new DatabaseUnavailableException("Failed to complete member registration.", ex);
        }
    }

    internal static async Task<RegistrationConflict> CheckConflictsInternalAsync(
        FitnessHomeDbContext db,
        string normalizedEmail,
        string? normalizedNic,
        CancellationToken ct)
    {
        bool emailExists = await db.Accounts
            .AnyAsync(a => a.Email == normalizedEmail, ct)
            .ConfigureAwait(false);

        bool nicExists = false;
        if (normalizedNic is not null)
        {
            nicExists = await db.Members.AnyAsync(m => m.Nic == normalizedNic, ct).ConfigureAwait(false)
                || await db.Trainers.AnyAsync(t => t.Nic == normalizedNic, ct).ConfigureAwait(false)
                || await db.Admins.AnyAsync(a => a.Nic == normalizedNic, ct).ConfigureAwait(false);
        }

        return (emailExists, nicExists) switch
        {
            (true, true) => RegistrationConflict.DuplicateEmailAndNic,
            (true, false) => RegistrationConflict.DuplicateEmail,
            (false, true) => RegistrationConflict.DuplicateNic,
            _ => RegistrationConflict.None
        };
    }

    private async Task CreateAndPersistSessionAsync(FitnessHomeDbContext db, int accountId, CancellationToken ct)
    {
        DateTime expiresUtc = DateTime.UtcNow.Add(SessionLifetime);
        string rawToken = await CreateSessionRowAsync(db, accountId, ct, expiresUtc).ConfigureAwait(false);
        await _sessionStore.SaveTokenAsync(rawToken, expiresUtc, ct).ConfigureAwait(false);
    }

    private static async Task<string> CreateSessionRowAsync(
        FitnessHomeDbContext db,
        int accountId,
        CancellationToken ct,
        DateTime? expiresUtc = null)
    {
        string rawToken = LocalSessionStore.GenerateRawToken();
        string tokenHash = LocalSessionStore.ComputeTokenHash(rawToken);
        DateTime utcNow = DateTime.UtcNow;

        db.UserSessions.Add(new UserSession
        {
            AccountId = accountId,
            TokenHash = tokenHash,
            MachineName = Environment.MachineName,
            CreatedUtc = utcNow,
            ExpiresUtc = expiresUtc ?? utcNow.Add(SessionLifetime),
            RevokedUtc = null
        });

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return rawToken;
    }
}
