using System.Text.RegularExpressions;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Domain;

/// <summary>
/// Pure validation rules for contact fields, Sri Lankan NICs, and phone numbers.
/// </summary>
public static partial class ContactValidator
{
    public const int MinimumMemberAgeYears = 14;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^\d{10}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    // Accepts modern 12-digit NICs and legacy 9-digit NICs ending in V or X.
    [GeneratedRegex(@"^(?:\d{9}[VvXx]|\d{12})$", RegexOptions.CultureInvariant)]
    private static partial Regex NicRegex();

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Trim().Length <= 100 && EmailRegex().IsMatch(email.Trim());

    public static bool IsValidPhone(string? phone) =>
        !string.IsNullOrWhiteSpace(phone) && PhoneRegex().IsMatch(phone.Trim());

    public static bool IsValidNic(string? nic, bool allowEmpty = true)
    {
        if (string.IsNullOrWhiteSpace(nic))
        {
            return allowEmpty;
        }

        return NicRegex().IsMatch(nic.Trim());
    }

    public static bool IsValidMemberBirthDate(DateOnly dateOfBirth, DateOnly referenceDate)
    {
        if (dateOfBirth.Year < 1900 || dateOfBirth > referenceDate)
        {
            return false;
        }

        return FitnessMetricsCalculator.CalculateAge(dateOfBirth, referenceDate) >= MinimumMemberAgeYears;
    }
}

/// <summary>
/// Pure card format, Luhn checksum, brand prefix, and expiry validation.
/// </summary>
public static class CardValidator
{
    public static string NormalizeDigits(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        Span<char> buffer = input.Length <= 64 ? stackalloc char[input.Length] : new char[input.Length];
        int count = 0;

        foreach (char c in input)
        {
            if (char.IsAsciiDigit(c))
            {
                buffer[count++] = c;
            }
        }

        return new string(buffer[..count]);
    }

    public static PaymentMethod? DetectBrand(string? cardNumber)
    {
        string digits = NormalizeDigits(cardNumber);
        if (digits.Length == 0)
        {
            return null;
        }

        if (digits[0] == '4')
        {
            return PaymentMethod.Visa;
        }

        if (digits.Length >= 2 && int.TryParse(digits.AsSpan(0, 2), out int prefix2) && prefix2 is >= 51 and <= 55)
        {
            return PaymentMethod.MasterCard;
        }

        if (digits.Length >= 4 && int.TryParse(digits.AsSpan(0, 4), out int prefix4) && prefix4 is >= 2221 and <= 2720)
        {
            return PaymentMethod.MasterCard;
        }

        return null;
    }

    public static bool PassesLuhn(string? cardNumber)
    {
        string digits = NormalizeDigits(cardNumber);
        if (digits.Length != 16)
        {
            return false;
        }

        int sum = 0;
        bool doubleDigit = false;

        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int n = digits[i] - '0';
            if (doubleDigit)
            {
                n *= 2;
                if (n > 9)
                {
                    n -= 9;
                }
            }

            sum += n;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    public static bool IsValidExpiry(string? expiryMonth, string? expiryYear, DateOnly referenceDate)
    {
        if (string.IsNullOrWhiteSpace(expiryMonth) || string.IsNullOrWhiteSpace(expiryYear))
        {
            return false;
        }

        if (!int.TryParse(expiryMonth.Trim(), out int month) || month is < 1 or > 12)
        {
            return false;
        }

        if (!int.TryParse(expiryYear.Trim(), out int year))
        {
            return false;
        }

        if (year < 100)
        {
            year += 2000;
        }

        if (year < referenceDate.Year || year > referenceDate.Year + 25)
        {
            return false;
        }

        return year > referenceDate.Year || month >= referenceDate.Month;
    }

    public static bool IsValidCard(CardPaymentDetails? card, PaymentMethod expectedMethod, DateOnly referenceDate)
    {
        if (card is null || string.IsNullOrWhiteSpace(card.CardHolder))
        {
            return false;
        }

        string cvc = NormalizeDigits(card.Cvc);
        if (cvc.Length is < 3 or > 4)
        {
            return false;
        }

        if (!PassesLuhn(card.CardNumber))
        {
            return false;
        }

        PaymentMethod? detected = DetectBrand(card.CardNumber);
        if (detected is null || detected.Value != expectedMethod)
        {
            return false;
        }

        return IsValidExpiry(card.ExpiryMonth, card.ExpiryYear, referenceDate);
    }
}
