using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FitnessHome.Tests.Security;

public sealed class SecurityTests
{
    [Fact]
    public void Argon2PasswordHasher_HashesVerifiesAndFlagsLegacyPbkdf2ForUpgrade()
    {
        Argon2PasswordHasher argon2 = new();
        Pbkdf2PasswordHasher legacy = new();

        string hash1 = argon2.Hash("YippeeKiYay!88");
        string hash2 = argon2.Hash("YippeeKiYay!88");

        Assert.StartsWith("$argon2id$", hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.Equal(PasswordVerificationStatus.Success, argon2.Verify("YippeeKiYay!88", hash1));
        Assert.Equal(PasswordVerificationStatus.Failed, argon2.Verify("WrongPass!88", hash1));

        string legacyHash = legacy.Hash("LegacyPass1!");
        Assert.Equal(PasswordVerificationStatus.SuccessRehashNeeded, argon2.Verify("LegacyPass1!", legacyHash));
        Assert.Equal(PasswordVerificationStatus.Failed, argon2.Verify("WrongPass1!", legacyHash));
    }

    [Fact]
    public void Pbkdf2PasswordHasher_SaltsAndVerifiesCorrectly()
    {
        Pbkdf2PasswordHasher hasher = new();

        string hash1 = hasher.Hash("StrongPass123!");
        string hash2 = hasher.Hash("StrongPass123!");

        Assert.StartsWith("PBKDF2$SHA512$210000$", hash1);
        Assert.NotEqual(hash1, hash2);

        Assert.Equal(PasswordVerificationStatus.Success, hasher.Verify("StrongPass123!", hash1));
        Assert.Equal(PasswordVerificationStatus.Failed, hasher.Verify("WrongPass123!", hash1));
        Assert.Equal(PasswordVerificationStatus.Failed, hasher.Verify("StrongPass123!", "d25b84ef6366cf96d6a5a23be45b842f"));
        Assert.Equal(PasswordVerificationStatus.Failed, hasher.Verify("StrongPass123!", "malformed$hash"));
    }

    [Fact]
    public void Pbkdf2PasswordHasher_FlagsLowerIterationHashForRehash()
    {
        Pbkdf2PasswordHasher hasher = new();
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2("LegacyPass1", salt, 10_000, HashAlgorithmName.SHA512, 32);
        string oldHash = $"PBKDF2$SHA512$10000${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";

        Assert.Equal(PasswordVerificationStatus.SuccessRehashNeeded, hasher.Verify("LegacyPass1", oldHash));
    }

    [Fact]
    public void DpapiSecretProtector_RoundTripsAndRejectsTampering()
    {
        DpapiSecretProtector protector = new();
        byte[] secret = Encoding.UTF8.GetBytes("TopSecretValue!2026");

        byte[] currentUserProtected = protector.ProtectCurrentUser(secret);
        Assert.NotEqual(secret, currentUserProtected);
        Assert.Equal(secret, protector.UnprotectCurrentUser(currentUserProtected));

        byte[] machineProtected = protector.ProtectLocalMachine(secret);
        Assert.Equal(secret, protector.UnprotectLocalMachine(machineProtected));

        machineProtected[^1] ^= 0xFF;
        Assert.Throws<CryptographicException>(() => protector.UnprotectLocalMachine(machineProtected));
    }

    [Fact]
    public async Task LocalSessionStore_PersistsClearsAndRecoversFromCorruption()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "FitnessHomeSessionTests_" + Guid.NewGuid().ToString("N"));
        string filePath = Path.Combine(tempDir, "session.dat");

        try
        {
            LocalSessionStore store = new(new DpapiSecretProtector(), NullLogger<LocalSessionStore>.Instance, filePath);

            await store.SaveTokenAsync("tok_abc123", DateTime.UtcNow.AddDays(1));
            Assert.Equal("tok_abc123", await store.LoadTokenAsync());

            await File.WriteAllBytesAsync(filePath, [1, 2, 3, 4, 5]);
            Assert.Null(await store.LoadTokenAsync());
            Assert.False(File.Exists(filePath));

            await store.SaveTokenAsync("tok_expired", DateTime.UtcNow.AddMinutes(-5));
            Assert.Null(await store.LoadTokenAsync());
            Assert.False(File.Exists(filePath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void DatabaseOptions_DefaultsToWindowsAuthSqlExpress()
    {
        DatabaseOptions defaults = new();

        Assert.Equal(DatabaseProvider.SqlServer, defaults.Provider);
        Assert.Equal(@".\SQLEXPRESS", defaults.Server);
        Assert.Equal("fitness-home", defaults.Database);
        Assert.Equal(DatabaseAuthMode.Windows, defaults.AuthMode);
    }

    [Fact]
    public void DatabaseOptions_ValidatesByProvider()
    {
        DatabaseOptions invalidSqlServer = new()
        {
            Provider = DatabaseProvider.SqlServer,
            Server = " ",
            Database = ""
        };
        List<ValidationResult> sqlErrors = [];
        Assert.False(Validator.TryValidateObject(invalidSqlServer, new ValidationContext(invalidSqlServer), sqlErrors, validateAllProperties: true));
        Assert.Equal(2, sqlErrors.Count);

        DatabaseOptions validSqlite = new()
        {
            Provider = DatabaseProvider.Sqlite,
            Server = "",
            Database = "",
            SqliteFilePath = @"%LocalAppData%\FitnessHome\fitnesshome.demo.db"
        };
        List<ValidationResult> sqliteErrors = [];
        Assert.True(Validator.TryValidateObject(validSqlite, new ValidationContext(validSqlite), sqliteErrors, validateAllProperties: true));
        Assert.Empty(sqliteErrors);
    }

    [Fact]
    public void ConnectionStringProvider_SqliteMode_CreatesDirectoryBuildsConnectionAndRejectsSaveSqlCredentials()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "FitnessHomeSqliteConnTests_" + Guid.NewGuid().ToString("N"));
        string nestedDir = Path.Combine(tempDir, "nested", "data");
        string dbPath = Path.Combine(nestedDir, "demo.db");

        try
        {
            ConnectionStringProvider provider = new(
                new StaticOptionsMonitor<DatabaseOptions>(new DatabaseOptions
                {
                    Provider = DatabaseProvider.Sqlite,
                    SqliteFilePath = dbPath
                }),
                new DpapiSecretProtector());

            string conn = provider.GetConnectionString();
            Assert.True(Directory.Exists(nestedDir));
            Assert.Contains($"Data Source={dbPath}", conn, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Mode=ReadWriteCreate", conn, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Cache=Shared", conn, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Foreign Keys=True", conn, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("Provider=Sqlite;", provider.GetConnectionSummary(), StringComparison.Ordinal);
            Assert.Throws<InvalidOperationException>(() => provider.SaveSqlCredentials("user", "pass"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DatabaseInitializer_FileBackedSqlite_DetectsEmptyCreatesSchemaAndSeedsIdempotently()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "FitnessHomeSqliteInitTests_" + Guid.NewGuid().ToString("N"));
        string dbPath = Path.Combine(tempDir, "fitnesshome.demo.db");

        try
        {
            ConnectionStringProvider connProvider = new(
                new StaticOptionsMonitor<DatabaseOptions>(new DatabaseOptions
                {
                    Provider = DatabaseProvider.Sqlite,
                    SqliteFilePath = dbPath
                }),
                new DpapiSecretProtector());

            DbContextOptions<FitnessHomeDbContext> options = new DbContextOptionsBuilder<FitnessHomeDbContext>()
                .UseSqlite(connProvider.GetConnectionString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options;

            SimpleDbContextFactory dbFactory = new(options);
            DatabaseSeeder seeder = new(dbFactory, new Argon2PasswordHasher(), NullLogger<DatabaseSeeder>.Instance);
            DatabaseInitializer initializer = new(dbFactory, seeder, NullLogger<DatabaseInitializer>.Instance);

            DatabaseHealthResult beforeInit = await initializer.CheckHealthAsync();
            Assert.False(beforeInit.CanConnect);
            Assert.True(beforeInit.IsEmpty);
            Assert.Empty(beforeInit.PendingMigrations);

            // Empty existing file should report reachable + empty schema.
            await File.WriteAllBytesAsync(dbPath, []);
            DatabaseHealthResult emptyFileHealth = await initializer.CheckHealthAsync();
            Assert.True(emptyFileHealth.CanConnect);
            Assert.True(emptyFileHealth.IsEmpty);
            Assert.Empty(emptyFileHealth.PendingMigrations);

            await initializer.MigrateAsync();

            DatabaseHealthResult afterInit = await initializer.CheckHealthAsync();
            Assert.True(afterInit.CanConnect);
            Assert.False(afterInit.IsEmpty);
            Assert.Empty(afterInit.PendingMigrations);

            await initializer.SeedDemoDataAsync();
            await initializer.SeedDemoDataAsync();

            await using FitnessHomeDbContext verifyDb = dbFactory.CreateDbContext();
            Assert.Equal(3, await verifyDb.Accounts.CountAsync());
            Assert.Equal(6, await verifyDb.MembershipPlans.CountAsync());
            Assert.Equal(1, await verifyDb.Members.CountAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private sealed class SimpleDbContextFactory(DbContextOptions<FitnessHomeDbContext> options) : IDbContextFactory<FitnessHomeDbContext>
    {
        public FitnessHomeDbContext CreateDbContext() => new(options);
    }

    [Fact]
    public void ConnectionStringProvider_UsesWindowsAuthAndProtectsOptionalSqlCreds()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "FitnessHomeConnTests_" + Guid.NewGuid().ToString("N"));
        string credPath = Path.Combine(tempDir, "db-credentials.dat");

        try
        {
            DpapiSecretProtector protector = new();

            ConnectionStringProvider winProvider = new(
                new StaticOptionsMonitor<DatabaseOptions>(new DatabaseOptions
                {
                    Server = @".\SQLEXPRESS",
                    Database = "fitness-home",
                    AuthMode = DatabaseAuthMode.Windows
                }),
                protector);

            string winConn = winProvider.GetConnectionString();
            Assert.Contains("Integrated Security=True", winConn, StringComparison.OrdinalIgnoreCase);

            ConnectionStringProvider sqlProvider = new(
                new StaticOptionsMonitor<DatabaseOptions>(new DatabaseOptions
                {
                    Server = @"192.168.1.50\SQLEXPRESS",
                    Database = "fitness-home",
                    AuthMode = DatabaseAuthMode.Sql,
                    CredentialsFilePath = credPath
                }),
                protector);

            sqlProvider.SaveSqlCredentials("fitnesshome_app", "UltraStrong!2026");
            string rawDiskText = Encoding.UTF8.GetString(File.ReadAllBytes(credPath));
            Assert.DoesNotContain("UltraStrong!2026", rawDiskText);

            string sqlConn = sqlProvider.GetConnectionString();
            Assert.Contains("User ID=fitnesshome_app", sqlConn, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Password=UltraStrong!2026", sqlConn, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
