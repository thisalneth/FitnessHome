using System.Security.Cryptography;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;

namespace FitnessHome.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const int CurrentIterations = 210_000;
    private const int SaltSizeBytes = 16;
    private const int KeySizeBytes = 32;
    private const string Prefix = "PBKDF2";
    private const string Algorithm = "SHA512";

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] derivedKey = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            CurrentIterations,
            HashAlgorithmName.SHA512,
            KeySizeBytes);

        try
        {
            return $"{Prefix}${Algorithm}${CurrentIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(derivedKey)}";
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derivedKey);
            CryptographicOperations.ZeroMemory(salt);
        }
    }

    public PasswordVerificationStatus Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
        {
            return PasswordVerificationStatus.Failed;
        }

        string[] parts = storedHash.Split('$');
        if (parts.Length != 5
            || !string.Equals(parts[0], Prefix, StringComparison.Ordinal)
            || !string.Equals(parts[1], Algorithm, StringComparison.Ordinal)
            || !int.TryParse(parts[2], out int iterations)
            || iterations <= 0)
        {
            return PasswordVerificationStatus.Failed;
        }

        byte[] salt;
        byte[] expectedKey;
        try
        {
            salt = Convert.FromBase64String(parts[3]);
            expectedKey = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return PasswordVerificationStatus.Failed;
        }

        if (salt.Length < 8 || expectedKey.Length == 0)
        {
            return PasswordVerificationStatus.Failed;
        }

        byte[] actualKey = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            expectedKey.Length);

        bool matched = CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
        CryptographicOperations.ZeroMemory(actualKey);
        CryptographicOperations.ZeroMemory(expectedKey);
        CryptographicOperations.ZeroMemory(salt);

        if (!matched)
        {
            return PasswordVerificationStatus.Failed;
        }

        return iterations < CurrentIterations
            ? PasswordVerificationStatus.SuccessRehashNeeded
            : PasswordVerificationStatus.Success;
    }
}
