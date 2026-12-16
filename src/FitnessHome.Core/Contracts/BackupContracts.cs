using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Contracts;

public sealed record BackupManifest(
    int FormatVersion,
    DatabaseProvider Provider,
    string DatabaseName,
    DateTime CreatedUtc,
    string CreatedBy,
    string MachineName,
    string PayloadFileName,
    long PayloadSizeBytes,
    string PayloadSha256,
    string? Notes,
    string AppVersion);

public sealed record BackupItemDto(
    string FileName,
    string FullPath,
    DatabaseProvider Provider,
    string DatabaseName,
    DateTime CreatedUtc,
    long SizeBytes,
    string Sha256Checksum,
    bool HasManifest,
    bool IsVerified,
    string? Notes,
    string Source);

public sealed record BackupStatusDto(
    DatabaseProvider Provider,
    string DatabaseName,
    string ActiveSourceSummary,
    string DefaultBackupDirectory,
    bool IsRemoteSqlServer,
    bool SupportsInAppBackup,
    bool SupportsInAppRestore,
    string? CapabilityNotice,
    int RetentionDays);

public sealed record BackupExecutionResultDto(
    BackupItemDto Backup,
    long DurationMs,
    bool Verified,
    int PrunedCount);

public sealed record RestoreVerificationResultDto(
    string ArchivePath,
    string FileName,
    DatabaseProvider? Provider,
    string DatabaseName,
    DateTime? CreatedUtc,
    long SizeBytes,
    string? StoredSha256,
    string? ComputedSha256,
    bool ChecksumMatches,
    bool ProviderMatches,
    bool HasManifest,
    bool IsValid,
    string? ErrorMessage);

public sealed record RestoreExecutionResultDto(
    string RestoredFromFileName,
    string? SafetyBackupFileName,
    long DurationMs,
    bool RequiresRelogin);

public interface IBackupService
{
    Task<BackupStatusDto> GetStatusAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BackupItemDto>> ListBackupsAsync(string? directoryOverride = null, CancellationToken ct = default);
    Task<BackupExecutionResultDto> CreateBackupAsync(string? destinationDirectory = null, string? notes = null, int? retentionDays = null, CancellationToken ct = default);
    Task<RestoreVerificationResultDto> VerifyBackupAsync(string archivePath, CancellationToken ct = default);
    Task<RestoreExecutionResultDto> RestoreBackupAsync(string archivePath, bool createSafetyBackup = true, CancellationToken ct = default);
    Task<string> ExportBackupAsync(string archivePath, string targetZipPath, CancellationToken ct = default);
    Task DeleteBackupAsync(string archivePath, string? managedDirectory = null, CancellationToken ct = default);
}
