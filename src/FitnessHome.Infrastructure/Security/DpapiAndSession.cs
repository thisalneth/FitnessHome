using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FitnessHome.Core.Contracts;
using FitnessHome.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace FitnessHome.Infrastructure.Security;

public sealed class DpapiSecretProtector : ISecretProtector
{
    private static readonly byte[] AppEntropy = Encoding.UTF8.GetBytes("FitnessHome.Desktop.DPAPI.v1");

    public byte[] ProtectCurrentUser(byte[] plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI protection is only supported on Windows.");
        }

        return ProtectedData.Protect(plaintext, AppEntropy, DataProtectionScope.CurrentUser);
    }

    public byte[] UnprotectCurrentUser(byte[] protectedBytes)
    {
        ArgumentNullException.ThrowIfNull(protectedBytes);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI protection is only supported on Windows.");
        }

        return ProtectedData.Unprotect(protectedBytes, AppEntropy, DataProtectionScope.CurrentUser);
    }

    public byte[] ProtectLocalMachine(byte[] plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI protection is only supported on Windows.");
        }

        return ProtectedData.Protect(plaintext, AppEntropy, DataProtectionScope.LocalMachine);
    }

    public byte[] UnprotectLocalMachine(byte[] protectedBytes)
    {
        ArgumentNullException.ThrowIfNull(protectedBytes);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI protection is only supported on Windows.");
        }

        return ProtectedData.Unprotect(protectedBytes, AppEntropy, DataProtectionScope.LocalMachine);
    }
}

public sealed class LocalSessionStore : ISessionStore
{
    private sealed record StoredSessionPayload(string Token, DateTime ExpiresUtc);

    private readonly ISecretProtector _protector;
    private readonly ILogger<LocalSessionStore> _logger;
    private readonly string _filePath;

    public LocalSessionStore(
        ISecretProtector protector,
        ILogger<LocalSessionStore> logger,
        string? filePath = null)
    {
        _protector = protector;
        _logger = logger;
        _filePath = string.IsNullOrWhiteSpace(filePath) ? AppPaths.SessionFilePath : filePath;
    }

    public async Task SaveTokenAsync(string token, DateTime expiresUtc, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StoredSessionPayload payload = new(token, expiresUtc);
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        byte[] protectedBytes = _protector.ProtectCurrentUser(jsonBytes);
        CryptographicOperations.ZeroMemory(jsonBytes);

        string tempFile = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        await File.WriteAllBytesAsync(tempFile, protectedBytes, ct).ConfigureAwait(false);
        File.Move(tempFile, _filePath, overwrite: true);
    }

    public async Task<string?> LoadTokenAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        try
        {
            byte[] protectedBytes = await File.ReadAllBytesAsync(_filePath, ct).ConfigureAwait(false);
            byte[] plainBytes = _protector.UnprotectCurrentUser(protectedBytes);
            try
            {
                StoredSessionPayload? payload = JsonSerializer.Deserialize<StoredSessionPayload>(plainBytes);
                if (payload is null || string.IsNullOrWhiteSpace(payload.Token) || payload.ExpiresUtc <= DateTime.UtcNow)
                {
                    await ClearAsync(ct).ConfigureAwait(false);
                    return null;
                }

                return payload.Token;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Local session file could not be read and will be cleared.");
            await ClearAsync(ct).ConfigureAwait(false);
            return null;
        }
    }

    public Task ClearAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Unable to delete local session file at {Path}.", _filePath);
        }

        return Task.CompletedTask;
    }

    public static string ComputeTokenHash(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(hash);
    }

    public static string GenerateRawToken()
    {
        byte[] random = RandomNumberGenerator.GetBytes(32);
        return Convert.ToHexStringLower(random);
    }
}

public sealed class UserSessionContext : IUserSessionContext
{
    private readonly Lock _lock = new();
    private AuthenticatedUser? _currentUser;

    public AuthenticatedUser? CurrentUser
    {
        get
        {
            lock (_lock)
            {
                return _currentUser;
            }
        }
    }

    public int? CurrentAccountId => CurrentUser?.AccountId;

    public void SetSession(AuthenticatedUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        lock (_lock)
        {
            _currentUser = user;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _currentUser = null;
        }
    }
}
