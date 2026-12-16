using FitnessHome.Core.Contracts;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FitnessHome.Tests.TestInfrastructure;

public sealed class StaticOptionsMonitor<T>(T currentValue) : IOptionsMonitor<T>
{
    public T CurrentValue => currentValue;
    public T Get(string? name) => currentValue;
    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

public sealed class SqliteTestDbFactory : IDbContextFactory<FitnessHomeDbContext>, IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<FitnessHomeDbContext> _options;

    private SqliteTestDbFactory(SqliteConnection connection, DbContextOptions<FitnessHomeDbContext> options)
    {
        _connection = connection;
        _options = options;
    }

    public static async Task<SqliteTestDbFactory> CreateAsync()
    {
        SqliteConnection connection = new("DataSource=:memory:");
        await connection.OpenAsync();

        DbContextOptions<FitnessHomeDbContext> options = new DbContextOptionsBuilder<FitnessHomeDbContext>()
            .UseSqlite(connection)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;

        await using FitnessHomeDbContext db = new(options);
        await db.Database.EnsureCreatedAsync();

        return new SqliteTestDbFactory(connection, options);
    }

    public FitnessHomeDbContext CreateDbContext() => new(_options);

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}

public sealed class TestEnvironment : IAsyncDisposable
{
    public string TempDirectory { get; }
    public string SessionFilePath { get; }
    public SqliteTestDbFactory DbFactory { get; }
    public IMemoryCache MemoryCache { get; }
    public DpapiSecretProtector SecretProtector { get; }
    public Argon2PasswordHasher PasswordHasher { get; }
    public LocalSessionStore SessionStore { get; }
    public UserSessionContext SessionContext { get; }
    public IOptionsMonitor<PaymentOptions> PaymentOptions { get; }
    public SimulatedPaymentGateway PaymentGateway { get; }
    public SimulatedCardCatalog DemoCardCatalog { get; }
    public DatabaseSeeder Seeder { get; }

    private TestEnvironment(SqliteTestDbFactory dbFactory)
    {
        TempDirectory = Path.Combine(Path.GetTempPath(), "FitnessHomeTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(TempDirectory);
        SessionFilePath = Path.Combine(TempDirectory, "session.dat");

        DbFactory = dbFactory;
        MemoryCache = new MemoryCache(new MemoryCacheOptions());
        SecretProtector = new DpapiSecretProtector();
        PasswordHasher = new Argon2PasswordHasher();
        SessionStore = new LocalSessionStore(SecretProtector, NullLogger<LocalSessionStore>.Instance, SessionFilePath);
        SessionContext = new UserSessionContext();
        PaymentOptions = new StaticOptionsMonitor<PaymentOptions>(new PaymentOptions { EnableSimulatedCards = true, AdmissionFeeLkr = 2700m });
        PaymentGateway = new SimulatedPaymentGateway(PaymentOptions);
        DemoCardCatalog = new SimulatedCardCatalog(PaymentOptions);
        Seeder = new DatabaseSeeder(DbFactory, PasswordHasher, NullLogger<DatabaseSeeder>.Instance);
    }

    public static async Task<TestEnvironment> CreateAsync()
    {
        SqliteTestDbFactory factory = await SqliteTestDbFactory.CreateAsync();
        return new TestEnvironment(factory);
    }

    public AuthService CreateAuthService() => new(
        DbFactory, PasswordHasher, SessionStore, SessionContext, PaymentGateway, PaymentOptions, NullLogger<AuthService>.Instance);

    public MembershipService CreateMembershipService() => new(
        DbFactory, MemoryCache, PaymentGateway, SessionContext, NullLogger<MembershipService>.Instance);

    public ScheduleService CreateScheduleService() => new(
        DbFactory, NullLogger<ScheduleService>.Instance);

    public AttendanceService CreateAttendanceService() => new(
        DbFactory, NullLogger<AttendanceService>.Instance);

    public AssessmentService CreateAssessmentService() => new(
        DbFactory, NullLogger<AssessmentService>.Instance);

    public FeedbackService CreateFeedbackService() => new(
        DbFactory, NullLogger<FeedbackService>.Instance);

    public MemberService CreateMemberService() => new(
        DbFactory, PasswordHasher, SessionStore, SessionContext, NullLogger<MemberService>.Instance);

    public PaymentService CreatePaymentService() => new(
        DbFactory, NullLogger<PaymentService>.Instance);

    public InquiryService CreateInquiryService() => new(
        DbFactory, NullLogger<InquiryService>.Instance);

    public StaffProfileService CreateStaffProfileService() => new(
        DbFactory, PasswordHasher, SessionStore, SessionContext, NullLogger<StaffProfileService>.Instance);

    public AdminService CreateAdminService() => new(
        DbFactory, PasswordHasher, NullLogger<AdminService>.Instance);

    public async ValueTask DisposeAsync()
    {
        MemoryCache.Dispose();
        await DbFactory.DisposeAsync();
        try
        {
            if (Directory.Exists(TempDirectory))
            {
                Directory.Delete(TempDirectory, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup lock in temp folder.
        }
    }
}
