using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure.Services;

public sealed class BackupService : IBackupService
{
    private const int CurrentManifestVersion = 1;
    private const string ManifestFileName = "manifest.json";
    private const string SafetyTag = "pre-restore";

    private static readonly SemaphoreSlim OperationLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IOptionsMonitor<DatabaseOptions> _dbOptions;
    private readonly IOptionsMonitor<BackupOptions> _backupOptions;
    private readonly IConnectionStringProvider _connectionStrings;
    private readonly IDatabaseInitializer _databaseInitializer;
    private readonly IMembershipService _membershipService;
    private readonly IUserSessionContext _sessionContext;
    private readonly ILogger<BackupService> _logger;

    public BackupService(
        IOptionsMonitor<DatabaseOptions> dbOptions,
        IOptionsMonitor<BackupOptions> backupOptions,
        IConnectionStringProvider connectionStrings,
        IDatabaseInitializer databaseInitializer,
        IMembershipService membershipService,
        IUserSessionContext sessionContext,
        ILogger<BackupService> logger)
    {
        _dbOptions = dbOptions;
        _backupOptions = backupOptions;
        _connectionStrings = connectionStrings;
        _databaseInitializer = databaseInitializer;
        _membershipService = membershipService;
        _sessionContext = sessionContext;
        _logger = logger;
    }

    public async Task<BackupStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        DatabaseOptions dbOpts = _dbOptions.CurrentValue;
        BackupOptions backupOpts = _backupOptions.CurrentValue;
        string defaultDir = ResolveBackupDirectory(dbOpts, backupOpts);

        if (dbOpts.Provider == DatabaseProvider.Sqlite)
        {
            string sqlitePath = _connectionStrings.GetResolvedSqliteFilePath();
            string dbName = Path.GetFileNameWithoutExtension(sqlitePath);
            if (string.IsNullOrWhiteSpace(dbName))
            {
                dbName = "fitnesshome.demo";
            }

            return new BackupStatusDto(
                DatabaseProvider.Sqlite,
                dbName,
                sqlitePath,
                defaultDir,
                IsRemoteSqlServer: false,
                SupportsInAppBackup: true,
                SupportsInAppRestore: true,
                CapabilityNotice: null,
                RetentionDays: backupOpts.RetentionDays);
        }

        bool isLocal = IsLocalSqlServer(dbOpts.Server);
        bool canBackup = false;
        bool canRestore = false;
        string? notice;

        if (!isLocal)
        {
            notice =
                $"Connected to remote/container SQL Server ({dbOpts.Server}). " +
                "SQL Server BACKUP/RESTORE writes to the server host disk; use deploy\\Backup-Database.ps1 on the database host or run restores there.";
        }
        else
        {
            (canBackup, canRestore, notice) = await ProbeSqlServerPermissionsAsync(dbOpts.Database, ct).ConfigureAwait(false);
        }

        return new BackupStatusDto(
            DatabaseProvider.SqlServer,
            dbOpts.Database,
            $"{dbOpts.Server} / {dbOpts.Database} ({dbOpts.AuthMode})",
            defaultDir,
            IsRemoteSqlServer: !isLocal,
            SupportsInAppBackup: canBackup,
            SupportsInAppRestore: canRestore,
            CapabilityNotice: notice,
            RetentionDays: backupOpts.RetentionDays);
    }

    public Task<IReadOnlyList<BackupItemDto>> ListBackupsAsync(string? directoryOverride = null, CancellationToken ct = default)
    {
        DatabaseOptions dbOpts = _dbOptions.CurrentValue;
        BackupOptions backupOpts = _backupOptions.CurrentValue;
        string dir = ResolveBackupDirectory(dbOpts, backupOpts, directoryOverride);

        if (!Directory.Exists(dir))
        {
            return Task.FromResult<IReadOnlyList<BackupItemDto>>([]);
        }

        List<BackupItemDto> items = [];
        foreach (string zipPath in Directory.EnumerateFiles(dir, "*.zip", SearchOption.TopDirectoryOnly))
        {
            ct.ThrowIfCancellationRequested();
            BackupItemDto? item = TryReadBackupMetadata(zipPath, dbOpts.Database);
            if (item is not null)
            {
                items.Add(item);
            }
        }

        IReadOnlyList<BackupItemDto> ordered = items
            .OrderByDescending(i => i.CreatedUtc)
            .ThenBy(i => i.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Task.FromResult(ordered);
    }

    public async Task<BackupExecutionResultDto> CreateBackupAsync(
        string? destinationDirectory = null,
        string? notes = null,
        int? retentionDays = null,
        CancellationToken ct = default)
    {
        EnsureAdministrator();

        await OperationLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await CreateBackupInternalAsync(
                destinationDirectory,
                notes,
                retentionDays,
                isSafetyBackup: false,
                ct).ConfigureAwait(false);
        }
        finally
        {
            OperationLock.Release();
        }
    }

    public async Task<RestoreVerificationResultDto> VerifyBackupAsync(string archivePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
        {
            return new RestoreVerificationResultDto(
                archivePath ?? string.Empty,
                Path.GetFileName(archivePath ?? string.Empty),
                null,
                string.Empty,
                null,
                0,
                null,
                null,
                ChecksumMatches: false,
                ProviderMatches: false,
                HasManifest: false,
                IsValid: false,
                ErrorMessage: "Backup archive file was not found.");
        }

        DatabaseOptions dbOpts = _dbOptions.CurrentValue;
        BackupOptions backupOpts = _backupOptions.CurrentValue;
        string fullArchivePath = Path.GetFullPath(archivePath);
        FileInfo fileInfo = new(fullArchivePath);
        string tempDir = CreateTempWorkDirectory();

        try
        {
            ExtractArchiveInspectionResult extracted = await ExtractAndInspectAsync(
                fullArchivePath,
                tempDir,
                backupOpts.MaxArchiveSizeMb,
                ct).ConfigureAwait(false);

            if (!extracted.Succeeded)
            {
                return new RestoreVerificationResultDto(
                    fullArchivePath,
                    fileInfo.Name,
                    extracted.Manifest?.Provider,
                    extracted.Manifest?.DatabaseName ?? dbOpts.Database,
                    extracted.Manifest?.CreatedUtc,
                    fileInfo.Length,
                    extracted.Manifest?.PayloadSha256,
                    null,
                    ChecksumMatches: false,
                    ProviderMatches: false,
                    HasManifest: extracted.Manifest is not null,
                    IsValid: false,
                    ErrorMessage: extracted.ErrorMessage);
            }

            string computedSha256 = await ComputeSha256HexAsync(extracted.PayloadPath!, ct).ConfigureAwait(false);
            DatabaseProvider detectedProvider = extracted.Manifest?.Provider
                ?? (extracted.PayloadPath!.EndsWith(".bak", StringComparison.OrdinalIgnoreCase)
                    ? DatabaseProvider.SqlServer
                    : DatabaseProvider.Sqlite);

            bool checksumMatches = extracted.Manifest is null
                || string.Equals(extracted.Manifest.PayloadSha256, computedSha256, StringComparison.OrdinalIgnoreCase);

            bool providerMatches = detectedProvider == dbOpts.Provider;

            if (!checksumMatches)
            {
                return new RestoreVerificationResultDto(
                    fullArchivePath,
                    fileInfo.Name,
                    detectedProvider,
                    extracted.Manifest?.DatabaseName ?? dbOpts.Database,
                    extracted.Manifest?.CreatedUtc,
                    fileInfo.Length,
                    extracted.Manifest?.PayloadSha256,
                    computedSha256,
                    ChecksumMatches: false,
                    ProviderMatches: providerMatches,
                    HasManifest: extracted.Manifest is not null,
                    IsValid: false,
                    ErrorMessage: "SHA-256 checksum mismatch. The archive may be corrupted or modified.");
            }

            if (!providerMatches)
            {
                return new RestoreVerificationResultDto(
                    fullArchivePath,
                    fileInfo.Name,
                    detectedProvider,
                    extracted.Manifest?.DatabaseName ?? dbOpts.Database,
                    extracted.Manifest?.CreatedUtc,
                    fileInfo.Length,
                    extracted.Manifest?.PayloadSha256,
                    computedSha256,
                    ChecksumMatches: true,
                    ProviderMatches: false,
                    HasManifest: extracted.Manifest is not null,
                    IsValid: false,
                    ErrorMessage: $"Backup engine mismatch: archive is {detectedProvider}, but this workstation uses {dbOpts.Provider}.");
            }

            if (detectedProvider == DatabaseProvider.Sqlite)
            {
                string? sqliteError = await VerifySqliteDatabaseAsync(extracted.PayloadPath!, requireSchema: true, ct).ConfigureAwait(false);
                if (sqliteError is not null)
                {
                    return new RestoreVerificationResultDto(
                        fullArchivePath,
                        fileInfo.Name,
                        detectedProvider,
                        extracted.Manifest?.DatabaseName ?? dbOpts.Database,
                        extracted.Manifest?.CreatedUtc ?? fileInfo.LastWriteTimeUtc,
                        fileInfo.Length,
                        extracted.Manifest?.PayloadSha256,
                        computedSha256,
                        ChecksumMatches: true,
                        ProviderMatches: true,
                        HasManifest: extracted.Manifest is not null,
                        IsValid: false,
                        ErrorMessage: sqliteError);
                }
            }
            else if (IsLocalSqlServer(dbOpts.Server))
            {
                await VerifySqlServerBackupFileAsync(extracted.PayloadPath!, ct).ConfigureAwait(false);
            }

            _logger.LogInformation(
                "Verified backup archive {Archive} ({Provider}, SHA256={ShaPrefix}).",
                fileInfo.Name,
                detectedProvider,
                computedSha256[..Math.Min(12, computedSha256.Length)]);

            return new RestoreVerificationResultDto(
                fullArchivePath,
                fileInfo.Name,
                detectedProvider,
                extracted.Manifest?.DatabaseName ?? dbOpts.Database,
                extracted.Manifest?.CreatedUtc ?? fileInfo.LastWriteTimeUtc,
                fileInfo.Length,
                extracted.Manifest?.PayloadSha256,
                computedSha256,
                ChecksumMatches: true,
                ProviderMatches: true,
                HasManifest: extracted.Manifest is not null,
                IsValid: true,
                ErrorMessage: null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Backup verification failed for {Archive}.", fullArchivePath);
            return new RestoreVerificationResultDto(
                fullArchivePath,
                fileInfo.Name,
                null,
                dbOpts.Database,
                null,
                fileInfo.Length,
                null,
                null,
                ChecksumMatches: false,
                ProviderMatches: false,
                HasManifest: false,
                IsValid: false,
                ErrorMessage: ex.Message);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    public async Task<RestoreExecutionResultDto> RestoreBackupAsync(
        string archivePath,
        bool createSafetyBackup = true,
        CancellationToken ct = default)
    {
        EnsureAdministrator();

        if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
        {
            throw new ValidationException("Selected backup archive does not exist.");
        }

        await OperationLock.WaitAsync(ct).ConfigureAwait(false);
        Stopwatch sw = Stopwatch.StartNew();
        string tempDir = CreateTempWorkDirectory();
        try
        {
            DatabaseOptions dbOpts = _dbOptions.CurrentValue;
            BackupOptions backupOpts = _backupOptions.CurrentValue;
            string fullArchivePath = Path.GetFullPath(archivePath);

            if (dbOpts.Provider == DatabaseProvider.SqlServer && !IsLocalSqlServer(dbOpts.Server))
            {
                throw new ValidationException(
                    $"Cannot perform in-app restore on remote/container SQL Server ({dbOpts.Server}). " +
                    "Copy the verified archive to the SQL Server host and restore it using sqlcmd or SSMS.");
            }

            ExtractArchiveInspectionResult extracted = await ExtractAndInspectAsync(
                fullArchivePath,
                tempDir,
                backupOpts.MaxArchiveSizeMb,
                ct).ConfigureAwait(false);

            if (!extracted.Succeeded)
            {
                throw new ValidationException(extracted.ErrorMessage ?? "Backup archive is invalid.");
            }

            DatabaseProvider archiveProvider = extracted.Manifest?.Provider
                ?? (extracted.PayloadPath!.EndsWith(".bak", StringComparison.OrdinalIgnoreCase)
                    ? DatabaseProvider.SqlServer
                    : DatabaseProvider.Sqlite);

            if (archiveProvider != dbOpts.Provider)
            {
                throw new ValidationException(
                    $"Cannot restore a {archiveProvider} backup into a {dbOpts.Provider} database.");
            }

            string computedSha256 = await ComputeSha256HexAsync(extracted.PayloadPath!, ct).ConfigureAwait(false);
            if (extracted.Manifest is not null
                && !string.Equals(extracted.Manifest.PayloadSha256, computedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("SHA-256 checksum mismatch. Restore aborted to protect live data.");
            }

            if (dbOpts.Provider == DatabaseProvider.Sqlite)
            {
                string? sqliteError = await VerifySqliteDatabaseAsync(extracted.PayloadPath!, requireSchema: true, ct).ConfigureAwait(false);
                if (sqliteError is not null)
                {
                    throw new ValidationException(sqliteError);
                }
            }
            else
            {
                await VerifySqlServerBackupFileAsync(extracted.PayloadPath!, ct).ConfigureAwait(false);
            }

            string? safetyBackupName = null;
            if (createSafetyBackup)
            {
                BackupExecutionResultDto safety = await CreateBackupInternalAsync(
                    destinationDirectory: Path.GetDirectoryName(fullArchivePath),
                    notes: $"Automatic pre-restore safety backup before restoring {Path.GetFileName(fullArchivePath)}",
                    retentionDays: null,
                    isSafetyBackup: true,
                    ct).ConfigureAwait(false);
                safetyBackupName = safety.Backup.FileName;
            }

            if (dbOpts.Provider == DatabaseProvider.Sqlite)
            {
                await RestoreSqlitePayloadAsync(extracted.PayloadPath!, ct).ConfigureAwait(false);
            }
            else
            {
                await RestoreSqlServerPayloadAsync(extracted.PayloadPath!, dbOpts.Database, ct).ConfigureAwait(false);
            }

            _membershipService.InvalidateCatalogCache();
            DatabaseHealthResult health = await _databaseInitializer.CheckHealthAsync(ct).ConfigureAwait(false);
            if (!health.CanConnect || health.IsEmpty)
            {
                throw new InvalidOperationException(
                    $"Database health check failed after restore: {health.ErrorMessage ?? "database appears empty"}.");
            }

            sw.Stop();
            _logger.LogInformation(
                "Admin {AdminEmail} restored database from {Archive} (Provider={Provider}, SafetyBackup={SafetyBackup}, SHA256={ShaPrefix}, ElapsedMs={ElapsedMs}).",
                _sessionContext.CurrentUser?.Email ?? "admin",
                Path.GetFileName(fullArchivePath),
                dbOpts.Provider,
                safetyBackupName ?? "none",
                computedSha256[..Math.Min(12, computedSha256.Length)],
                sw.ElapsedMilliseconds);

            return new RestoreExecutionResultDto(
                Path.GetFileName(fullArchivePath),
                safetyBackupName,
                sw.ElapsedMilliseconds,
                RequiresRelogin: true);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
            OperationLock.Release();
        }
    }

    public Task<string> ExportBackupAsync(string archivePath, string targetZipPath, CancellationToken ct = default)
    {
        EnsureAdministrator();

        if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
        {
            throw new ValidationException("Selected backup archive does not exist.");
        }

        if (string.IsNullOrWhiteSpace(targetZipPath))
        {
            throw new ValidationException("Choose a valid destination file path.");
        }

        string fullTarget = Path.GetFullPath(targetZipPath);
        if (!fullTarget.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            fullTarget += ".zip";
        }

        string? parentDir = Path.GetDirectoryName(fullTarget);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Directory.CreateDirectory(parentDir);
        }

        ct.ThrowIfCancellationRequested();
        string tempPath = $"{fullTarget}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.Copy(Path.GetFullPath(archivePath), tempPath, overwrite: true);
            File.Move(tempPath, fullTarget, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                TryDeleteFile(tempPath);
            }
        }

        _logger.LogInformation(
            "Admin {AdminEmail} exported backup {Source} to {Target}.",
            _sessionContext.CurrentUser?.Email ?? "admin",
            Path.GetFileName(archivePath),
            fullTarget);

        return Task.FromResult(fullTarget);
    }

    public Task DeleteBackupAsync(string archivePath, string? managedDirectory = null, CancellationToken ct = default)
    {
        EnsureAdministrator();
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(archivePath))
        {
            throw new ValidationException("No backup archive selected.");
        }

        string allowedDir = Path.GetFullPath(ResolveBackupDirectory(_dbOptions.CurrentValue, _backupOptions.CurrentValue, managedDirectory));
        string allowedPrefix = EnsureTrailingSeparator(allowedDir);
        string fullTarget = Path.GetFullPath(archivePath);

        if (!fullTarget.StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Only archives inside the active backup directory can be deleted here.");
        }

        if (!fullTarget.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Only .zip backup archives can be deleted.");
        }

        if (!File.Exists(fullTarget))
        {
            throw new EntityNotFoundException($"Backup archive '{Path.GetFileName(fullTarget)}' was not found.");
        }

        File.Delete(fullTarget);

        _logger.LogInformation(
            "Admin {AdminEmail} deleted backup archive {Archive}.",
            _sessionContext.CurrentUser?.Email ?? "admin",
            Path.GetFileName(fullTarget));

        return Task.CompletedTask;
    }

    private async Task<BackupExecutionResultDto> CreateBackupInternalAsync(
        string? destinationDirectory,
        string? notes,
        int? retentionDays,
        bool isSafetyBackup,
        CancellationToken ct)
    {
        DatabaseOptions dbOpts = _dbOptions.CurrentValue;
        BackupOptions backupOpts = _backupOptions.CurrentValue;
        string targetDir = ResolveBackupDirectory(dbOpts, backupOpts, destinationDirectory);
        Directory.CreateDirectory(targetDir);

        if (dbOpts.Provider == DatabaseProvider.SqlServer && !IsLocalSqlServer(dbOpts.Server))
        {
            throw new ValidationException(
                $"Cannot create an in-app backup on remote/container SQL Server ({dbOpts.Server}). " +
                "Run deploy\\Backup-Database.ps1 on the SQL Server host.");
        }

        Stopwatch sw = Stopwatch.StartNew();
        DateTime createdUtc = DateTime.UtcNow;
        string timestamp = createdUtc.ToLocalTime().ToString("yyyyMMdd_HHmmss");
        string dbName = dbOpts.Provider == DatabaseProvider.Sqlite
            ? Path.GetFileNameWithoutExtension(_connectionStrings.GetResolvedSqliteFilePath())
            : dbOpts.Database;
        if (string.IsNullOrWhiteSpace(dbName))
        {
            dbName = "fitness-home";
        }

        string safeName = SanitizeFileStem(dbName);
        string providerTag = dbOpts.Provider.ToString().ToLowerInvariant();
        string suffix = isSafetyBackup ? $"_{SafetyTag}" : string.Empty;
        string archiveName = $"{safeName}_{timestamp}{suffix}_{providerTag}.zip";
        string archivePath = Path.Combine(targetDir, archiveName);
        if (File.Exists(archivePath))
        {
            string uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
            archiveName = $"{safeName}_{timestamp}_{uniqueSuffix}{suffix}_{providerTag}.zip";
            archivePath = Path.Combine(targetDir, archiveName);
        }

        string tempDir = CreateTempWorkDirectory();
        string? sqlTempBak = null;

        try
        {
            string payloadPath;
            string payloadEntryName;

            if (dbOpts.Provider == DatabaseProvider.Sqlite)
            {
                payloadEntryName = $"{safeName}.db";
                payloadPath = Path.Combine(tempDir, payloadEntryName);
                await CreateSqliteHotBackupAsync(payloadPath, ct).ConfigureAwait(false);

                string? integrityError = await VerifySqliteDatabaseAsync(payloadPath, requireSchema: true, ct).ConfigureAwait(false);
                if (integrityError is not null)
                {
                    throw new InvalidOperationException($"Created SQLite backup failed integrity check: {integrityError}");
                }
            }
            else
            {
                payloadEntryName = $"{safeName}_{timestamp}.bak";
                // SQL Server service account writes directly to targetDir when ACL allows; keep unique temp name.
                sqlTempBak = Path.Combine(targetDir, $"{safeName}_{timestamp}_{Guid.NewGuid():N}.bak");
                await CreateSqlServerBackupAsync(dbOpts.Database, sqlTempBak, ct).ConfigureAwait(false);
                await VerifySqlServerBackupFileAsync(sqlTempBak, ct).ConfigureAwait(false);
                payloadPath = sqlTempBak;
            }

            long payloadSize = new FileInfo(payloadPath).Length;
            string sha256 = await ComputeSha256HexAsync(payloadPath, ct).ConfigureAwait(false);

            BackupManifest manifest = new(
                FormatVersion: CurrentManifestVersion,
                Provider: dbOpts.Provider,
                DatabaseName: dbName,
                CreatedUtc: createdUtc,
                CreatedBy: _sessionContext.CurrentUser?.Email ?? Environment.UserName,
                MachineName: Environment.MachineName,
                PayloadFileName: payloadEntryName,
                PayloadSizeBytes: payloadSize,
                PayloadSha256: sha256,
                Notes: string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                AppVersion: Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "2.0.0.0");

            string tempZipPath = $"{archivePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                using (FileStream zipStream = new(tempZipPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                using (ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: false))
                {
                    archive.CreateEntryFromFile(payloadPath, payloadEntryName, CompressionLevel.Optimal);
                    ZipArchiveEntry manifestEntry = archive.CreateEntry(ManifestFileName, CompressionLevel.Optimal);
                    await using Stream manifestStream = manifestEntry.Open();
                    await JsonSerializer.SerializeAsync(manifestStream, manifest, JsonOptions, ct).ConfigureAwait(false);
                }

                File.Move(tempZipPath, archivePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempZipPath))
                {
                    TryDeleteFile(tempZipPath);
                }
            }

            int effectiveRetention = retentionDays ?? backupOpts.RetentionDays;
            int pruned = isSafetyBackup ? 0 : PruneExpiredArchives(targetDir, safeName, effectiveRetention);

            sw.Stop();
            FileInfo finalInfo = new(archivePath);
            BackupItemDto item = new(
                finalInfo.Name,
                finalInfo.FullName,
                manifest.Provider,
                manifest.DatabaseName,
                manifest.CreatedUtc,
                finalInfo.Length,
                manifest.PayloadSha256,
                HasManifest: true,
                IsVerified: true,
                Notes: manifest.Notes,
                Source: isSafetyBackup ? "Safety Backup" : "In-App");

            _logger.LogInformation(
                "Admin {AdminEmail} created backup {Archive} ({Provider}, Size={SizeBytes} bytes, SHA256={ShaPrefix}, Pruned={Pruned}, ElapsedMs={ElapsedMs}).",
                manifest.CreatedBy,
                item.FileName,
                item.Provider,
                item.SizeBytes,
                item.Sha256Checksum[..Math.Min(12, item.Sha256Checksum.Length)],
                pruned,
                sw.ElapsedMilliseconds);

            return new BackupExecutionResultDto(item, sw.ElapsedMilliseconds, Verified: true, pruned);
        }
        finally
        {
            if (sqlTempBak is not null)
            {
                TryDeleteFile(sqlTempBak);
            }

            TryDeleteDirectory(tempDir);
        }
    }

    private async Task CreateSqliteHotBackupAsync(string destinationPath, CancellationToken ct)
    {
        string sourcePath = _connectionStrings.GetResolvedSqliteFilePath();
        if (!File.Exists(sourcePath))
        {
            throw new ValidationException($"SQLite database file '{sourcePath}' does not exist yet.");
        }

        string? dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        SqliteConnectionStringBuilder srcBuilder = new()
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        };
        SqliteConnectionStringBuilder destBuilder = new()
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        };

        await using (SqliteConnection source = new(srcBuilder.ConnectionString))
        await using (SqliteConnection destination = new(destBuilder.ConnectionString))
        {
            await source.OpenAsync(ct).ConfigureAwait(false);
            await destination.OpenAsync(ct).ConfigureAwait(false);
            source.BackupDatabase(destination);
        }

        SqliteConnection.ClearAllPools();
    }

    private async Task RestoreSqlitePayloadAsync(string extractedDbPath, CancellationToken ct)
    {
        string livePath = _connectionStrings.GetResolvedSqliteFilePath();
        string? liveDir = Path.GetDirectoryName(livePath);
        if (!string.IsNullOrEmpty(liveDir))
        {
            Directory.CreateDirectory(liveDir);
        }

        string rollbackPath = $"{livePath}.{Guid.NewGuid():N}.rollback";
        string walPath = $"{livePath}-wal";
        string shmPath = $"{livePath}-shm";
        string walRollback = $"{rollbackPath}-wal";
        string shmRollback = $"{rollbackPath}-shm";

        SqliteConnection.ClearAllPools();
        ct.ThrowIfCancellationRequested();

        bool movedLive = false;
        bool movedWal = false;
        bool movedShm = false;

        try
        {
            if (File.Exists(livePath))
            {
                File.Move(livePath, rollbackPath, overwrite: true);
                movedLive = true;
            }

            if (File.Exists(walPath))
            {
                File.Move(walPath, walRollback, overwrite: true);
                movedWal = true;
            }

            if (File.Exists(shmPath))
            {
                File.Move(shmPath, shmRollback, overwrite: true);
                movedShm = true;
            }

            File.Copy(extractedDbPath, livePath, overwrite: true);

            string? verifyError = await VerifySqliteDatabaseAsync(livePath, requireSchema: true, ct).ConfigureAwait(false);
            if (verifyError is not null)
            {
                throw new InvalidOperationException($"Restored SQLite database failed integrity verification: {verifyError}");
            }

            TryDeleteFile(rollbackPath);
            TryDeleteFile(walRollback);
            TryDeleteFile(shmRollback);
        }
        catch
        {
            SqliteConnection.ClearAllPools();
            TryDeleteFile(livePath);
            TryDeleteFile(walPath);
            TryDeleteFile(shmPath);

            if (movedLive && File.Exists(rollbackPath))
            {
                File.Move(rollbackPath, livePath, overwrite: true);
            }

            if (movedWal && File.Exists(walRollback))
            {
                File.Move(walRollback, walPath, overwrite: true);
            }

            if (movedShm && File.Exists(shmRollback))
            {
                File.Move(shmRollback, shmPath, overwrite: true);
            }

            throw;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private async Task<string?> VerifySqliteDatabaseAsync(string filePath, bool requireSchema, CancellationToken ct)
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = filePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        };

        try
        {
            await using SqliteConnection conn = new(builder.ConnectionString);
            await conn.OpenAsync(ct).ConfigureAwait(false);

            await using (SqliteCommand integrityCmd = conn.CreateCommand())
            {
                integrityCmd.CommandText = "PRAGMA integrity_check;";
                string? result = Convert.ToString(await integrityCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    return $"SQLite integrity check failed: {result ?? "unknown error"}";
                }
            }

            if (requireSchema)
            {
                await using SqliteCommand tableCmd = conn.CreateCommand();
                tableCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('accounts', 'members', 'trainers', 'membership_plans');";
                long count = Convert.ToInt64(await tableCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                if (count < 4)
                {
                    return "Archive does not appear to contain a valid FitnessHome database schema.";
                }
            }

            return null;
        }
        catch (SqliteException ex)
        {
            return $"SQLite verification error: {ex.Message}";
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private async Task<(bool CanBackup, bool CanRestore, string? Notice)> ProbeSqlServerPermissionsAsync(string databaseName, CancellationToken ct)
    {
        try
        {
            await using SqlConnection conn = new(_connectionStrings.GetConnectionString());
            await conn.OpenAsync(ct).ConfigureAwait(false);

            await using SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT
                    CASE WHEN IS_SRVROLEMEMBER('sysadmin') = 1 OR IS_ROLEMEMBER('db_owner') = 1 OR IS_ROLEMEMBER('db_backupoperator') = 1 THEN 1 ELSE 0 END,
                    CASE WHEN IS_SRVROLEMEMBER('sysadmin') = 1 OR IS_SRVROLEMEMBER('dbcreator') = 1 THEN 1 ELSE 0 END;
                """;
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (!await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                return (false, false, "Could not inspect SQL Server backup permissions.");
            }

            bool canBackup = reader.GetInt32(0) == 1;
            bool canRestore = reader.GetInt32(1) == 1;

            if (canBackup && canRestore)
            {
                return (true, true, null);
            }

            if (canBackup)
            {
                return (true, false,
                    $"In-app backups enabled for [{databaseName}], but full restore requires sysadmin or dbcreator rights on SQL Server.");
            }

            return (false, false,
                $"Least-privilege login detected. Re-run Setup-SqlExpress.ps1 with -EnableInAppBackups to grant db_backupoperator on [{databaseName}], or use deploy\\Backup-Database.ps1.");
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            _logger.LogDebug(ex, "Could not probe SQL Server backup permissions.");
            return (false, false, $"SQL Server permission check unavailable: {ex.Message}");
        }
    }

    private async Task CreateSqlServerBackupAsync(string databaseName, string targetBakPath, CancellationToken ct)
    {
        string dbBracket = EscapeSqlBracket(databaseName);
        string bakLiteral = EscapeSqlLiteral(targetBakPath);

        try
        {
            await using SqlConnection conn = new(_connectionStrings.GetMasterConnectionString());
            await conn.OpenAsync(ct).ConfigureAwait(false);

            await using SqlCommand cmd = conn.CreateCommand();
            cmd.CommandTimeout = 300;
            cmd.CommandText = $"BACKUP DATABASE [{dbBracket}] TO DISK = N'{bakLiteral}' WITH INIT, CHECKSUM;";
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL Server backup failed for [{Database}].", databaseName);
            throw new ValidationException(
                $"SQL Server backup failed: {ex.Message} Ensure this login has db_backupoperator and the SQL Server service account can write to '{Path.GetDirectoryName(targetBakPath)}'.");
        }
    }

    private async Task VerifySqlServerBackupFileAsync(string bakPath, CancellationToken ct)
    {
        string bakLiteral = EscapeSqlLiteral(bakPath);
        try
        {
            await using SqlConnection conn = new(_connectionStrings.GetMasterConnectionString());
            await conn.OpenAsync(ct).ConfigureAwait(false);

            await using SqlCommand cmd = conn.CreateCommand();
            cmd.CommandTimeout = 300;
            cmd.CommandText = $"RESTORE VERIFYONLY FROM DISK = N'{bakLiteral}' WITH CHECKSUM;";
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            _logger.LogWarning(ex, "SQL Server backup verification failed for '{BakPath}'.", bakPath);
            throw new ValidationException($"SQL Server backup verification failed: {ex.Message}");
        }
    }

    private async Task RestoreSqlServerPayloadAsync(string bakPath, string databaseName, CancellationToken ct)
    {
        string dbBracket = EscapeSqlBracket(databaseName);
        string bakLiteral = EscapeSqlLiteral(bakPath);

        SqlConnection.ClearAllPools();

        await using SqlConnection conn = new(_connectionStrings.GetMasterConnectionString());
        await conn.OpenAsync(ct).ConfigureAwait(false);

        bool switchedSingleUser = false;
        try
        {
            await using (SqlCommand singleCmd = conn.CreateCommand())
            {
                singleCmd.CommandTimeout = 120;
                singleCmd.CommandText = $"ALTER DATABASE [{dbBracket}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;";
                await singleCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                switchedSingleUser = true;
            }

            await using (SqlCommand restoreCmd = conn.CreateCommand())
            {
                restoreCmd.CommandTimeout = 600;
                restoreCmd.CommandText = $"RESTORE DATABASE [{dbBracket}] FROM DISK = N'{bakLiteral}' WITH REPLACE, CHECKSUM;";
                await restoreCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL Server restore failed for [{Database}].", databaseName);
            throw new ValidationException(
                $"SQL Server restore failed: {ex.Message} Full restore requires sysadmin or dbcreator permissions and SQL Server read access to the archive.");
        }
        finally
        {
            if (switchedSingleUser)
            {
                try
                {
                    await using SqlCommand multiCmd = conn.CreateCommand();
                    multiCmd.CommandTimeout = 60;
                    multiCmd.CommandText = $"ALTER DATABASE [{dbBracket}] SET MULTI_USER;";
                    await multiCmd.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed returning [{Database}] to MULTI_USER mode after restore.", databaseName);
                }
            }

            SqlConnection.ClearAllPools();
        }
    }

    private static BackupItemDto? TryReadBackupMetadata(string zipPath, string fallbackDatabaseName)
    {
        try
        {
            FileInfo fi = new(zipPath);
            using ZipArchive archive = ZipFile.OpenRead(zipPath);

            ZipArchiveEntry? manifestEntry = archive.GetEntry(ManifestFileName);
            if (manifestEntry is not null)
            {
                using Stream stream = manifestEntry.Open();
                BackupManifest? manifest = JsonSerializer.Deserialize<BackupManifest>(stream, JsonOptions);
                if (manifest is not null)
                {
                    bool isSafety = fi.Name.Contains($"_{SafetyTag}_", StringComparison.OrdinalIgnoreCase);
                    return new BackupItemDto(
                        fi.Name,
                        fi.FullName,
                        manifest.Provider,
                        manifest.DatabaseName,
                        manifest.CreatedUtc,
                        fi.Length,
                        manifest.PayloadSha256,
                        HasManifest: true,
                        IsVerified: true,
                        Notes: manifest.Notes,
                        Source: isSafety ? "Safety Backup" : "In-App");
                }
            }

            ZipArchiveEntry? bakEntry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase));
            if (bakEntry is not null)
            {
                return new BackupItemDto(
                    fi.Name,
                    fi.FullName,
                    DatabaseProvider.SqlServer,
                    fallbackDatabaseName,
                    fi.LastWriteTimeUtc,
                    fi.Length,
                    string.Empty,
                    HasManifest: false,
                    IsVerified: false,
                    Notes: "Legacy Backup-Database.ps1 archive",
                    Source: "Legacy Script");
            }

            ZipArchiveEntry? dbEntry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".db", StringComparison.OrdinalIgnoreCase));
            if (dbEntry is not null)
            {
                return new BackupItemDto(
                    fi.Name,
                    fi.FullName,
                    DatabaseProvider.Sqlite,
                    Path.GetFileNameWithoutExtension(dbEntry.Name),
                    fi.LastWriteTimeUtc,
                    fi.Length,
                    string.Empty,
                    HasManifest: false,
                    IsVerified: false,
                    Notes: "Archive without manifest.json",
                    Source: "External");
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private sealed record ExtractArchiveInspectionResult(
        bool Succeeded,
        BackupManifest? Manifest,
        string? PayloadPath,
        string? ErrorMessage);

    private static async Task<ExtractArchiveInspectionResult> ExtractAndInspectAsync(
        string archivePath,
        string destinationDir,
        int maxArchiveSizeMb,
        CancellationToken ct)
    {
        long maxBytes = Math.Max(16L, maxArchiveSizeMb) * 1024L * 1024L;
        long totalExtracted = 0;
        string rootPrefix = EnsureTrailingSeparator(Path.GetFullPath(destinationDir));
        BackupManifest? manifest = null;
        string? payloadPath = null;

        using ZipArchive archive = ZipFile.OpenRead(archivePath);
        if (archive.Entries.Count == 0)
        {
            return new ExtractArchiveInspectionResult(false, null, null, "Backup archive is empty.");
        }

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();

            // Skip directory entries.
            if (string.IsNullOrEmpty(entry.Name))
            {
                continue;
            }

            string targetPath = Path.GetFullPath(Path.Combine(destinationDir, entry.FullName));
            if (!targetPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return new ExtractArchiveInspectionResult(
                    false,
                    null,
                    null,
                    $"Archive rejected due to unsafe path entry '{entry.FullName}'.");
            }

            totalExtracted += entry.Length;
            if (totalExtracted > maxBytes)
            {
                return new ExtractArchiveInspectionResult(
                    false,
                    null,
                    null,
                    $"Archive uncompressed size exceeds the {maxArchiveSizeMb} MB safety limit.");
            }

            string? entryDir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(entryDir))
            {
                Directory.CreateDirectory(entryDir);
            }

            entry.ExtractToFile(targetPath, overwrite: true);

            if (string.Equals(entry.FullName, ManifestFileName, StringComparison.OrdinalIgnoreCase))
            {
                await using FileStream fs = File.OpenRead(targetPath);
                manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(fs, JsonOptions, ct).ConfigureAwait(false);
            }
            else if (entry.Name.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
                || entry.Name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
            {
                if (payloadPath is not null)
                {
                    return new ExtractArchiveInspectionResult(false, manifest, null, "Archive contains multiple database payload files.");
                }

                payloadPath = targetPath;
            }
        }

        if (payloadPath is null)
        {
            return new ExtractArchiveInspectionResult(false, manifest, null, "Archive does not contain a .db or .bak database payload.");
        }

        if (manifest is not null && !string.IsNullOrWhiteSpace(manifest.PayloadFileName)
            && !string.Equals(Path.GetFileName(payloadPath), manifest.PayloadFileName, StringComparison.OrdinalIgnoreCase))
        {
            return new ExtractArchiveInspectionResult(false, manifest, null, "Archive payload file name does not match manifest.json.");
        }

        return new ExtractArchiveInspectionResult(true, manifest, payloadPath, null);
    }

    private int PruneExpiredArchives(string directory, string safeDbStem, int retentionDays)
    {
        if (retentionDays <= 0 || !Directory.Exists(directory))
        {
            return 0;
        }

        DateTime cutoffUtc = DateTime.UtcNow.AddDays(-retentionDays);
        int pruned = 0;

        foreach (string file in Directory.EnumerateFiles(directory, $"{safeDbStem}_*.zip", SearchOption.TopDirectoryOnly))
        {
            FileInfo fi = new(file);
            if (fi.Name.Contains($"_{SafetyTag}_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (fi.LastWriteTimeUtc < cutoffUtc)
            {
                try
                {
                    fi.Delete();
                    pruned++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not prune expired backup archive {Archive}.", fi.Name);
                }
            }
        }

        return pruned;
    }

    private void EnsureAdministrator()
    {
        if (_sessionContext.CurrentUser?.Role != UserRole.Administrator)
        {
            throw new UnauthorizedAccessException("Only Administrators can perform database backup or restore operations.");
        }
    }

    private static string ResolveBackupDirectory(DatabaseOptions dbOpts, BackupOptions backupOpts, string? overrideDir = null)
    {
        string raw;
        if (!string.IsNullOrWhiteSpace(overrideDir))
        {
            raw = Environment.ExpandEnvironmentVariables(overrideDir.Trim());
        }
        else if (!string.IsNullOrWhiteSpace(backupOpts.Directory))
        {
            raw = Environment.ExpandEnvironmentVariables(backupOpts.Directory.Trim());
        }
        else
        {
            raw = dbOpts.Provider == DatabaseProvider.Sqlite
                ? AppPaths.LocalBackupsDirectory
                : AppPaths.BackupsDirectory;
        }

        return Path.IsPathRooted(raw)
            ? Path.GetFullPath(raw)
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, raw));
    }

    private static bool IsLocalSqlServer(string server)
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return false;
        }

        string trimmed = server.Trim();
        if (trimmed.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[4..];
        }

        int commaIndex = trimmed.IndexOf(',');
        if (commaIndex >= 0)
        {
            trimmed = trimmed[..commaIndex];
        }

        int slashIndex = trimmed.IndexOf('\\');
        string host = slashIndex >= 0 ? trimmed[..slashIndex] : trimmed;

        return host is "." or "(local)" or "localhost" or "127.0.0.1"
            || string.Equals(host, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ComputeSha256HexAsync(string filePath, CancellationToken ct)
    {
        await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        byte[] hash = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string SanitizeFileStem(string value)
    {
        char[] chars = value.Select(c => char.IsLetterOrDigit(c) || c is '_' or '-' ? c : '_').ToArray();
        return new string(chars).Trim('_');
    }

    private static string EscapeSqlBracket(string identifier) => identifier.Replace("]", "]]");
    private static string EscapeSqlLiteral(string value) => value.Replace("'", "''");

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar) || path.EndsWith(Path.AltDirectorySeparatorChar)
            ? path
            : path + Path.DirectorySeparatorChar;

    private static string CreateTempWorkDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "FitnessHome-Backup", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort cleanup of temporary artifacts.
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup of temporary artifacts.
        }
    }
}
