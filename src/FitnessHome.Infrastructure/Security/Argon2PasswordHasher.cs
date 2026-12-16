using System.Security.Cryptography;
using System.Text;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using Isopoh.Cryptography.Argon2;
using Isopoh.Cryptography.SecureArray;

namespace FitnessHome.Infrastructure.Security;

/// <summary>
/// OWASP-compliant Argon2id password hasher with transparent legacy PBKDF2-SHA512
/// verification that flags legacy hashes for automatic rehash on next sign-in.
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    public const int MemoryCostKiB = 19_456;
    public const int TimeCost = 3;
    public const int Lanes = 1;
    private const int SaltLengthBytes = 16;
    private const int HashLengthBytes = 32;

    private readonly Pbkdf2PasswordHasher _legacyPbkdf2 = new();

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltLengthBytes);

        try
        {
            Argon2Config config = new()
            {
                Type = Argon2Type.HybridAddressing,
                Version = Argon2Version.Nineteen,
                TimeCost = TimeCost,
                MemoryCost = MemoryCostKiB,
                Lanes = Lanes,
                Threads = Lanes,
                Password = passwordBytes,
                Salt = salt,
                HashLength = HashLengthBytes
            };

            using Argon2 argon2 = new(config);
            using SecureArray<byte> hash = argon2.Hash();
            return config.EncodeString(hash.Buffer);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            CryptographicOperations.ZeroMemory(salt);
        }
    }

    public PasswordVerificationStatus Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
        {
            return PasswordVerificationStatus.Failed;
        }

        if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            PasswordVerificationStatus legacyStatus = _legacyPbkdf2.Verify(password, storedHash);
            return legacyStatus == PasswordVerificationStatus.Failed
                ? PasswordVerificationStatus.Failed
                : PasswordVerificationStatus.SuccessRehashNeeded;
        }

        if (!storedHash.StartsWith("$argon2id$", StringComparison.Ordinal))
        {
            return PasswordVerificationStatus.Failed;
        }

        try
        {
            if (!Argon2.Verify(storedHash, password))
            {
                return PasswordVerificationStatus.Failed;
            }

            return NeedsRehash(storedHash)
                ? PasswordVerificationStatus.SuccessRehashNeeded
                : PasswordVerificationStatus.Success;
        }
        catch (ArgumentException)
        {
            return PasswordVerificationStatus.Failed;
        }
        catch (FormatException)
        {
            return PasswordVerificationStatus.Failed;
        }
    }

    private static bool NeedsRehash(string phcHash)
    {
        // PHC format: $argon2id$v=19$m=19456,t=3,p=1$<salt>$<hash>
        string[] parts = phcHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 5)
        {
            return true;
        }

        int parsedM = 0;
        int parsedT = 0;
        int parsedP = 0;

        foreach (string param in parts[2].Split(','))
        {
            if (param.StartsWith("m=", StringComparison.Ordinal))
            {
                int.TryParse(param.AsSpan(2), out parsedM);
            }
            else if (param.StartsWith("t=", StringComparison.Ordinal))
            {
                int.TryParse(param.AsSpan(2), out parsedT);
            }
            else if (param.StartsWith("p=", StringComparison.Ordinal))
            {
                int.TryParse(param.AsSpan(2), out parsedP);
            }
        }

        return parsedM < MemoryCostKiB || parsedT < TimeCost || parsedP < Lanes;
    }
}
