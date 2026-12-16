using System.ComponentModel.DataAnnotations;
using FitnessHome.Core.Enums;

namespace FitnessHome.Infrastructure.Configuration;

public static class AppPaths
{
    public const string AppFolderName = "FitnessHome";

    public static string ProgramDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), AppFolderName);

    public static string LocalAppDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);

    public static string LogsDirectory => Path.Combine(LocalAppDataDirectory, "logs");

    public static string SessionFilePath => Path.Combine(LocalAppDataDirectory, "session.dat");

    public static string DbCredentialsFilePath => Path.Combine(ProgramDataDirectory, "db-credentials.dat");

    public static string DemoSqliteFilePath => Path.Combine(LocalAppDataDirectory, "fitnesshome.demo.db");

    public static string BackupsDirectory => Path.Combine(ProgramDataDirectory, "backups");

    public static string LocalBackupsDirectory => Path.Combine(LocalAppDataDirectory, "backups");

    public static string ProductionOverrideConfigPath => Path.Combine(ProgramDataDirectory, "appsettings.json");
}

public sealed class DatabaseOptions : IValidatableObject
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.SqlServer;

    public string Server { get; set; } = @".\SQLEXPRESS";

    public string Database { get; set; } = "fitness-home";

    public string? SqliteFilePath { get; set; }

    public DatabaseAuthMode AuthMode { get; set; } = DatabaseAuthMode.Windows;

    public bool Encrypt { get; set; } = true;

    public bool TrustServerCertificate { get; set; } = true;

    [Range(1, 120)]
    public int ConnectTimeoutSeconds { get; set; } = 10;

    [Range(5, 300)]
    public int CommandTimeoutSeconds { get; set; } = 30;

    [Range(1, 500)]
    public int MaxPoolSize { get; set; } = 50;

    public bool AutoMigrate { get; set; }

    public bool SeedDemoData { get; set; }

    public string? CredentialsFilePath { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Provider == DatabaseProvider.SqlServer)
        {
            if (string.IsNullOrWhiteSpace(Server))
            {
                yield return new ValidationResult(
                    "Database:Server is required when Database:Provider is SqlServer.",
                    [nameof(Server)]);
            }

            if (string.IsNullOrWhiteSpace(Database))
            {
                yield return new ValidationResult(
                    "Database:Database is required when Database:Provider is SqlServer.",
                    [nameof(Database)]);
            }
        }
        else if (Provider == DatabaseProvider.Sqlite && !string.IsNullOrWhiteSpace(SqliteFilePath))
        {
            string expanded = Environment.ExpandEnvironmentVariables(SqliteFilePath);
            if (expanded.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                yield return new ValidationResult(
                    "Database:SqliteFilePath contains invalid path characters.",
                    [nameof(SqliteFilePath)]);
            }
        }
    }
}

public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    public bool EnableSimulatedCards { get; set; } = true;

    [Range(0, 1_000_000)]
    public decimal AdmissionFeeLkr { get; set; } = 2700m;
}

public sealed class BackupOptions
{
    public const string SectionName = "Backups";

    public string? Directory { get; set; }

    [Range(1, 3650)]
    public int RetentionDays { get; set; } = 30;

    [Range(16, 10240)]
    public int MaxArchiveSizeMb { get; set; } = 1024;
}
