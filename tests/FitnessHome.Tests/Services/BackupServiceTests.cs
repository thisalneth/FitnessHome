using System.IO.Compression;
using System.Text.Json;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace FitnessHome.Tests.Services;

public sealed class BackupServiceTests
{
    private sealed class FileSqliteFixture : IAsyncDisposable
    {
        public string RootDir { get; }
        public string DbPath { get; }
        public string BackupDir { get; }
        public FileDbContextFactory DbFactory { get; }
        public IMemoryCache Cache { get; }
        public UserSessionContext SessionContext { get; }
        public ConnectionStringProvider ConnectionProvider { get; }
        public DatabaseSeeder Seeder { get; }
        public DatabaseInitializer Initializer { get; }
        public MembershipService MembershipService { get; }
        public BackupService BackupService { get; }

        private FileSqliteFixture()
        {
            RootDir = Path.Combine(Path.GetTempPath(), "FitnessHomeBackupTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(RootDir);
            DbPath = Path.Combine(RootDir, "fitnesshome.demo.db");
            BackupDir = Path.Combine(RootDir, "backups");
            Directory.CreateDirectory(BackupDir);

            StaticOptionsMonitor<DatabaseOptions> dbOpts = new(new DatabaseOptions
            {
                Provider = DatabaseProvider.Sqlite,
                SqliteFilePath = DbPath
            });
            StaticOptionsMonitor<BackupOptions> backupOpts = new(new BackupOptions
            {
                Directory = BackupDir,
                RetentionDays = 30,
                MaxArchiveSizeMb = 64
            });
            StaticOptionsMonitor<PaymentOptions> payOpts = new(new PaymentOptions());

            ConnectionProvider = new ConnectionStringProvider(dbOpts, new DpapiSecretProtector());
            DbFactory = new FileDbContextFactory(ConnectionProvider.GetConnectionString());
            Cache = new MemoryCache(new MemoryCacheOptions());
            SessionContext = new UserSessionContext();
            SessionContext.SetSession(new AuthenticatedUser(
                AccountId: 1,
                ProfileId: 1,
                Role: UserRole.Administrator,
                FirstName: "Test",
                LastName: "Admin",
                Email: "admin@fitnesshome.test",
                Phone: "0771234567",
                Nic: null));

            Argon2PasswordHasher hasher = new();
            Seeder = new DatabaseSeeder(DbFactory, hasher, NullLogger<DatabaseSeeder>.Instance);
            Initializer = new DatabaseInitializer(DbFactory, Seeder, NullLogger<DatabaseInitializer>.Instance);
            MembershipService = new MembershipService(
                DbFactory,
                Cache,
                new SimulatedPaymentGateway(payOpts),
                SessionContext,
                NullLogger<MembershipService>.Instance);

            BackupService = new BackupService(
                dbOpts,
                backupOpts,
                ConnectionProvider,
                Initializer,
                MembershipService,
                SessionContext,
                NullLogger<BackupService>.Instance);
        }

        public static async Task<FileSqliteFixture> CreateSeededAsync()
        {
            FileSqliteFixture fixture = new();
            await fixture.Initializer.MigrateAsync();
            await fixture.Initializer.SeedDemoDataAsync();
            return fixture;
        }

        public ValueTask DisposeAsync()
        {
            Cache.Dispose();
            ConnectionProvider.Dispose();
            SqliteConnection.ClearAllPools();
            try
            {
                if (Directory.Exists(RootDir))
                {
                    Directory.Delete(RootDir, recursive: true);
                }
            }
            catch
            {
                // Best-effort cleanup of temp directory.
            }

            return ValueTask.CompletedTask;
        }
    }

    private sealed class FileDbContextFactory(string connectionString) : IDbContextFactory<FitnessHomeDbContext>
    {
        public FitnessHomeDbContext CreateDbContext()
        {
            DbContextOptions<FitnessHomeDbContext> options = new DbContextOptionsBuilder<FitnessHomeDbContext>()
                .UseSqlite(connectionString)
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options;
            return new FitnessHomeDbContext(options);
        }
    }

    [Fact]
    public async Task CreateBackupAsync_Sqlite_CreatesVerifiedZipWithManifestAndSha256()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();

        BackupExecutionResultDto created = await fx.BackupService.CreateBackupAsync(notes: "Initial snapshot");

        Assert.True(created.Verified);
        Assert.Equal(0, created.PrunedCount);
        Assert.True(File.Exists(created.Backup.FullPath));
        Assert.True(created.Backup.HasManifest);
        Assert.Equal(DatabaseProvider.Sqlite, created.Backup.Provider);
        Assert.Equal("Initial snapshot", created.Backup.Notes);
        Assert.Equal(64, created.Backup.Sha256Checksum.Length);

        RestoreVerificationResultDto verified = await fx.BackupService.VerifyBackupAsync(created.Backup.FullPath);
        Assert.True(verified.IsValid);
        Assert.True(verified.ChecksumMatches);
        Assert.True(verified.ProviderMatches);
        Assert.Equal(created.Backup.Sha256Checksum, verified.ComputedSha256);

        IReadOnlyList<BackupItemDto> listed = await fx.BackupService.ListBackupsAsync();
        Assert.Single(listed);
        Assert.Equal(created.Backup.FileName, listed[0].FileName);
    }

    [Fact]
    public async Task VerifyBackupAsync_TamperedPayload_ReturnsChecksumMismatch()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        BackupExecutionResultDto created = await fx.BackupService.CreateBackupAsync();

        string tamperedZip = Path.Combine(fx.BackupDir, "tampered.zip");
        File.Copy(created.Backup.FullPath, tamperedZip);
        using (ZipArchive archive = ZipFile.Open(tamperedZip, ZipArchiveMode.Update))
        {
            ZipArchiveEntry dbEntry = archive.Entries.First(e => e.Name.EndsWith(".db", StringComparison.OrdinalIgnoreCase));
            using Stream s = dbEntry.Open();
            s.Seek(0, SeekOrigin.Begin);
            s.WriteByte((byte)(s.ReadByte() ^ 0xFF));
        }

        RestoreVerificationResultDto result = await fx.BackupService.VerifyBackupAsync(tamperedZip);
        Assert.False(result.IsValid);
        Assert.False(result.ChecksumMatches);
        Assert.Contains("checksum", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyBackupAsync_ZipSlipEntry_RejectsTraversalPath()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        string maliciousZip = Path.Combine(fx.BackupDir, "zipslip.zip");
        using (ZipArchive archive = ZipFile.Open(maliciousZip, ZipArchiveMode.Create))
        {
            ZipArchiveEntry entry = archive.CreateEntry("../../escape.db");
            await using StreamWriter writer = new(entry.Open());
            await writer.WriteAsync("evil");
        }

        RestoreVerificationResultDto result = await fx.BackupService.VerifyBackupAsync(maliciousZip);
        Assert.False(result.IsValid);
        Assert.Contains("unsafe path", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyBackupAsync_ProviderMismatch_FlagsInvalidForRestore()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        string sqlServerZip = Path.Combine(fx.BackupDir, "sqlserver_backup.zip");
        using (ZipArchive archive = ZipFile.Open(sqlServerZip, ZipArchiveMode.Create))
        {
            ZipArchiveEntry payload = archive.CreateEntry("fitness-home.bak");
            await using (Stream s = payload.Open())
            {
                await s.WriteAsync("fake bak"u8.ToArray());
            }

            ZipArchiveEntry manifest = archive.CreateEntry("manifest.json");
            await using Stream ms = manifest.Open();
            await JsonSerializer.SerializeAsync(ms, new BackupManifest(
                FormatVersion: 1,
                Provider: DatabaseProvider.SqlServer,
                DatabaseName: "fitness-home",
                CreatedUtc: DateTime.UtcNow,
                CreatedBy: "admin@test",
                MachineName: "TEST",
                PayloadFileName: "fitness-home.bak",
                PayloadSizeBytes: 8,
                PayloadSha256: Convert.ToHexString(System.Security.Cryptography.SHA256.HashData("fake bak"u8)).ToLowerInvariant(),
                Notes: null,
                AppVersion: "2.0.0.0"));
        }

        RestoreVerificationResultDto result = await fx.BackupService.VerifyBackupAsync(sqlServerZip);
        Assert.False(result.IsValid);
        Assert.False(result.ProviderMatches);
        Assert.Contains("mismatch", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RestoreBackupAsync_Sqlite_RestoresDataCreatesSafetyBackupAndInvalidatesCache()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();

        // Warm plans cache & capture baseline.
        IReadOnlyList<MembershipPlanDto> originalPlans = await fx.MembershipService.GetAllPlansAsync();
        int originalPlanCount = originalPlans.Count;
        Assert.True(originalPlanCount >= 6);

        BackupExecutionResultDto snapshot = await fx.BackupService.CreateBackupAsync(notes: "Before adding plan");

        // Mutate database after backup.
        int leadTrainerId = originalPlans[0].TrainerId;
        await fx.MembershipService.SavePlanAsync(new SaveMembershipPlanRequest(null, leadTrainerId, "Temp Restore Test", 9999m, ["Test benefit"]));
        IReadOnlyList<MembershipPlanDto> mutatedPlans = await fx.MembershipService.GetAllPlansAsync();
        Assert.Equal(originalPlanCount + 1, mutatedPlans.Count);

        RestoreExecutionResultDto restored = await fx.BackupService.RestoreBackupAsync(snapshot.Backup.FullPath, createSafetyBackup: true);

        Assert.True(restored.RequiresRelogin);
        Assert.NotNull(restored.SafetyBackupFileName);
        Assert.True(File.Exists(Path.Combine(fx.BackupDir, restored.SafetyBackupFileName)));

        // Cache must have been invalidated, so GetAllPlansAsync reflects the restored snapshot immediately.
        IReadOnlyList<MembershipPlanDto> afterRestorePlans = await fx.MembershipService.GetAllPlansAsync();
        Assert.Equal(originalPlanCount, afterRestorePlans.Count);
        Assert.DoesNotContain(afterRestorePlans, p => p.PlanName == "Temp Restore Test");
    }

    [Fact]
    public async Task CreateBackupAsync_RetentionDays_PrunesOnlyExpiredManagedArchives()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();

        string oldManaged = Path.Combine(fx.BackupDir, "fitnesshome_demo_20200101_000000_sqlite.zip");
        string oldSafety = Path.Combine(fx.BackupDir, "fitnesshome_demo_20200101_000000_pre-restore_sqlite.zip");
        string unrelated = Path.Combine(fx.BackupDir, "other_notes_20200101.zip");
        await File.WriteAllTextAsync(oldManaged, "old");
        await File.WriteAllTextAsync(oldSafety, "safety");
        await File.WriteAllTextAsync(unrelated, "keep");
        DateTime oldDate = DateTime.UtcNow.AddDays(-60);
        File.SetLastWriteTimeUtc(oldManaged, oldDate);
        File.SetLastWriteTimeUtc(oldSafety, oldDate);
        File.SetLastWriteTimeUtc(unrelated, oldDate);

        BackupExecutionResultDto created = await fx.BackupService.CreateBackupAsync(retentionDays: 30);

        Assert.Equal(1, created.PrunedCount);
        Assert.False(File.Exists(oldManaged));
        Assert.True(File.Exists(oldSafety));
        Assert.True(File.Exists(unrelated));
    }

    [Fact]
    public async Task MutatingOperations_NonAdminUser_ThrowsUnauthorizedAccessException()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        BackupExecutionResultDto created = await fx.BackupService.CreateBackupAsync();

        fx.SessionContext.SetSession(new AuthenticatedUser(
            AccountId: 2,
            ProfileId: 2,
            Role: UserRole.Member,
            FirstName: "Regular",
            LastName: "Member",
            Email: "member@fitnesshome.test",
            Phone: "0771234567",
            Nic: null));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fx.BackupService.CreateBackupAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fx.BackupService.RestoreBackupAsync(created.Backup.FullPath));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fx.BackupService.ExportBackupAsync(created.Backup.FullPath, Path.Combine(fx.RootDir, "out.zip")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fx.BackupService.DeleteBackupAsync(created.Backup.FullPath));
    }

    [Fact]
    public async Task ListBackupsAsync_LegacyZipWithoutManifest_DetectsAsLegacy()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        string legacyZip = Path.Combine(fx.BackupDir, "fitness-home_20260101_020000.zip");
        using (ZipArchive archive = ZipFile.Open(legacyZip, ZipArchiveMode.Create))
        {
            ZipArchiveEntry entry = archive.CreateEntry("fitness-home_20260101_020000.bak");
            await using Stream s = entry.Open();
            await s.WriteAsync("legacy"u8.ToArray());
        }

        IReadOnlyList<BackupItemDto> listed = await fx.BackupService.ListBackupsAsync();
        Assert.Single(listed);
        Assert.False(listed[0].HasManifest);
        Assert.Equal("Legacy Script", listed[0].Source);
        Assert.Equal(DatabaseProvider.SqlServer, listed[0].Provider);
    }

    [Fact]
    public async Task ExportAndDeleteBackupAsync_WorksAndBlocksDeleteOutsideDirectory()
    {
        await using FileSqliteFixture fx = await FileSqliteFixture.CreateSeededAsync();
        BackupExecutionResultDto created = await fx.BackupService.CreateBackupAsync();

        string exportedTarget = Path.Combine(fx.RootDir, "exports", "copy.zip");
        string actualExported = await fx.BackupService.ExportBackupAsync(created.Backup.FullPath, exportedTarget);
        Assert.True(File.Exists(actualExported));

        await Assert.ThrowsAsync<ValidationException>(() => fx.BackupService.DeleteBackupAsync(actualExported, fx.BackupDir));
        Assert.True(File.Exists(actualExported));

        await fx.BackupService.DeleteBackupAsync(created.Backup.FullPath, fx.BackupDir);
        Assert.False(File.Exists(created.Backup.FullPath));
    }
}
