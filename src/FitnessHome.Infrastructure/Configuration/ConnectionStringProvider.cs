using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure.Configuration;

public interface IConnectionStringProvider
{
    string GetConnectionString();
    string GetMasterConnectionString();
    string GetResolvedSqliteFilePath();
    string GetConnectionSummary();
    void SaveSqlCredentials(string userId, string password, string? targetPath = null);
}

public sealed record ProtectedSqlCredentials(string UserId, string Password);

public sealed class ConnectionStringProvider : IConnectionStringProvider, IDisposable
{
    private readonly IOptionsMonitor<DatabaseOptions> _options;
    private readonly ISecretProtector _secretProtector;
    private readonly IDisposable? _changeToken;
    private readonly Lock _cacheLock = new();

    private string? _cachedConnectionString;

    public ConnectionStringProvider(
        IOptionsMonitor<DatabaseOptions> options,
        ISecretProtector secretProtector)
    {
        _options = options;
        _secretProtector = secretProtector;
        _changeToken = _options.OnChange(_ => InvalidateCache());
    }

    public string GetConnectionString()
    {
        lock (_cacheLock)
        {
            if (_cachedConnectionString is not null)
            {
                return _cachedConnectionString;
            }

            string built = BuildConnectionString();
            _cachedConnectionString = built;
            return built;
        }
    }

    private string BuildConnectionString()
    {
        DatabaseOptions opts = _options.CurrentValue;

        if (opts.Provider == DatabaseProvider.Sqlite)
        {
            string resolvedPath = ResolveSqliteFilePath(opts);
            string? dir = Path.GetDirectoryName(resolvedPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            SqliteConnectionStringBuilder sqliteBuilder = new()
            {
                DataSource = resolvedPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared,
                ForeignKeys = true
            };

            return sqliteBuilder.ConnectionString;
        }

        if (string.IsNullOrWhiteSpace(opts.Server))
        {
            throw new InvalidOperationException("Database:Server configuration cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(opts.Database))
        {
            throw new InvalidOperationException("Database:Database configuration cannot be empty.");
        }

        SqlConnectionStringBuilder builder = new()
        {
            DataSource = opts.Server,
            InitialCatalog = opts.Database,
            ApplicationName = "FitnessHome.Desktop",
            Pooling = true,
            MinPoolSize = 1,
            MaxPoolSize = opts.MaxPoolSize,
            ConnectTimeout = opts.ConnectTimeoutSeconds,
            Encrypt = opts.Encrypt ? SqlConnectionEncryptOption.Mandatory : SqlConnectionEncryptOption.Optional,
            TrustServerCertificate = opts.TrustServerCertificate,
            MultipleActiveResultSets = false
        };

        if (opts.AuthMode == DatabaseAuthMode.Windows)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            string credPath = string.IsNullOrWhiteSpace(opts.CredentialsFilePath)
                ? AppPaths.DbCredentialsFilePath
                : Environment.ExpandEnvironmentVariables(opts.CredentialsFilePath);

            if (!File.Exists(credPath))
            {
                throw new InvalidOperationException(
                    $"SQL Authentication is enabled, but encrypted credentials file '{credPath}' was not found. " +
                    "Run setup with --configure-db or switch Database:AuthMode to Windows.");
            }

            byte[] protectedBytes = File.ReadAllBytes(credPath);
            byte[] plainBytes = _secretProtector.UnprotectLocalMachine(protectedBytes);
            ProtectedSqlCredentials? creds;
            try
            {
                creds = JsonSerializer.Deserialize<ProtectedSqlCredentials>(plainBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }

            if (creds is null || string.IsNullOrWhiteSpace(creds.UserId) || string.IsNullOrEmpty(creds.Password))
            {
                throw new InvalidOperationException("Stored encrypted SQL credentials file is invalid or empty.");
            }

            builder.IntegratedSecurity = false;
            builder.UserID = creds.UserId;
            builder.Password = creds.Password;
        }

        return builder.ConnectionString;
    }

    public string GetMasterConnectionString()
    {
        if (_options.CurrentValue.Provider == DatabaseProvider.Sqlite)
        {
            throw new NotSupportedException("SQLite does not have a master database connection string.");
        }

        SqlConnectionStringBuilder builder = new(GetConnectionString())
        {
            InitialCatalog = "master",
            Pooling = false
        };

        return builder.ConnectionString;
    }

    public string GetResolvedSqliteFilePath() => ResolveSqliteFilePath(_options.CurrentValue);

    public string GetConnectionSummary()
    {
        DatabaseOptions opts = _options.CurrentValue;
        if (opts.Provider == DatabaseProvider.Sqlite)
        {
            return $"Provider=Sqlite; DataSource={ResolveSqliteFilePath(opts)}";
        }

        return $"Provider=SqlServer; Server={opts.Server}; Database={opts.Database}; AuthMode={opts.AuthMode}; Encrypt={opts.Encrypt}";
    }

    public void SaveSqlCredentials(string userId, string password, string? targetPath = null)
    {
        if (_options.CurrentValue.Provider == DatabaseProvider.Sqlite)
        {
            throw new InvalidOperationException(
                "SQL Server credentials cannot be saved while Database:Provider is set to Sqlite.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        string? configuredPath = _options.CurrentValue.CredentialsFilePath;
        string path = !string.IsNullOrWhiteSpace(targetPath)
            ? Environment.ExpandEnvironmentVariables(targetPath)
            : !string.IsNullOrWhiteSpace(configuredPath)
                ? Environment.ExpandEnvironmentVariables(configuredPath)
                : AppPaths.DbCredentialsFilePath;

        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        ProtectedSqlCredentials payload = new(userId.Trim(), password);
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        byte[] protectedBytes;
        try
        {
            protectedBytes = _secretProtector.ProtectLocalMachine(jsonBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(jsonBytes);
        }

        string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        File.WriteAllBytes(tempPath, protectedBytes);
        File.Move(tempPath, path, overwrite: true);

        InvalidateCache();
    }

    public void Dispose()
    {
        _changeToken?.Dispose();
    }

    private static string ResolveSqliteFilePath(DatabaseOptions opts)
    {
        string raw = string.IsNullOrWhiteSpace(opts.SqliteFilePath)
            ? AppPaths.DemoSqliteFilePath
            : Environment.ExpandEnvironmentVariables(opts.SqliteFilePath);

        if (string.Equals(raw, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return raw;
        }

        return Path.IsPathRooted(raw)
            ? Path.GetFullPath(raw)
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, raw));
    }

    private void InvalidateCache()
    {
        lock (_cacheLock)
        {
            _cachedConnectionString = null;
        }
    }
}
