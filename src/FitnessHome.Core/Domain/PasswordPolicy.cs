namespace FitnessHome.Core.Domain;

public sealed record PasswordPolicyEvaluation(
    bool HasRequiredCharacters,
    bool HasRequiredLength,
    bool PasswordsMatch)
{
    public bool IsValidForSingleInput => HasRequiredCharacters && HasRequiredLength;
    public bool IsValidWithConfirmation => HasRequiredCharacters && HasRequiredLength && PasswordsMatch;
}

public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    public static PasswordPolicyEvaluation Evaluate(string? password, string? confirmPassword = null)
    {
        if (string.IsNullOrEmpty(password))
        {
            return new PasswordPolicyEvaluation(false, false, false);
        }

        bool hasUpper = false;
        bool hasLower = false;
        bool hasDigit = false;

        foreach (char c in password)
        {
            if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsLower(c)) hasLower = true;
            else if (char.IsDigit(c)) hasDigit = true;

            if (hasUpper && hasLower && hasDigit)
            {
                break;
            }
        }

        bool hasRequiredChars = hasUpper && hasLower && hasDigit;
        bool hasRequiredLength = password.Length >= MinLength && password.Length <= MaxLength;
        bool matches = confirmPassword is null || string.Equals(password, confirmPassword, StringComparison.Ordinal);

        return new PasswordPolicyEvaluation(hasRequiredChars, hasRequiredLength, matches);
    }
}

public static class MemberIdFormatter
{
    public static string FormatMemberId(int memberId) => $"M{memberId:D3}";
    public static string FormatTrainerId(int trainerId) => $"T{trainerId:D3}";
    public static string FormatAdminId(int adminId) => $"A{adminId:D3}";

    public static bool TryParseMemberId(string? rawInput, out int memberId) =>
        TryParsePrefixedId(rawInput, 'M', out memberId);

    public static bool TryParseTrainerId(string? rawInput, out int trainerId) =>
        TryParsePrefixedId(rawInput, 'T', out trainerId);

    public static bool TryParseAdminId(string? rawInput, out int adminId) =>
        TryParsePrefixedId(rawInput, 'A', out adminId);

    private static bool TryParsePrefixedId(string? rawInput, char prefix, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return false;
        }

        ReadOnlySpan<char> trimmed = rawInput.AsSpan().Trim();
        if (trimmed.Length > 0 && char.ToUpperInvariant(trimmed[0]) == prefix)
        {
            trimmed = trimmed[1..];
        }

        return int.TryParse(trimmed, out id) && id > 0;
    }
}
