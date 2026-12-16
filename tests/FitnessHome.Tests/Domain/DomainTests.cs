using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;

namespace FitnessHome.Tests.Domain;

public sealed class DomainTests
{
    [Fact]
    public void CalculateAge_AccountsForBirthdayBeforeAndAfterToday()
    {
        DateOnly referenceDate = new(2026, 6, 15);

        Assert.Equal(25, FitnessMetricsCalculator.CalculateAge(new DateOnly(2001, 6, 14), referenceDate));
        Assert.Equal(25, FitnessMetricsCalculator.CalculateAge(new DateOnly(2001, 6, 15), referenceDate));
        Assert.Equal(24, FitnessMetricsCalculator.CalculateAge(new DateOnly(2001, 6, 16), referenceDate));
    }

    [Theory]
    [InlineData(Gender.Male, ActivityLevel.Sedentary, 2009)]
    [InlineData(Gender.Male, ActivityLevel.LightlyActive, 2301)]
    [InlineData(Gender.Male, ActivityLevel.ModeratelyActive, 2594)]
    [InlineData(Gender.Male, ActivityLevel.VeryActive, 2887)]
    [InlineData(Gender.Male, ActivityLevel.SuperActive, 3180)]
    [InlineData(Gender.Female, ActivityLevel.ModeratelyActive, 2337)]
    public void CalculateMetrics_ComputesExpectedTdeeAndComplementaryBfpLbm(
        Gender gender,
        ActivityLevel level,
        int expectedCalories)
    {
        DateOnly today = new(2026, 6, 15);
        DateOnly dob = new(2001, 1, 1); // age 25

        BodyCompositionMetrics metrics = FitnessMetricsCalculator.CalculateMetrics(
            heightCm: 175,
            weightKg: 70,
            dateOfBirth: dob,
            gender: gender,
            activityLevel: level,
            referenceDate: today);

        Assert.Equal(expectedCalories, metrics.DailyCalorieNeeds);
        Assert.InRange(metrics.BodyFatPercentage, 0.0, 100.0);
        Assert.Equal(100.0, metrics.BodyFatPercentage + metrics.LeanBodyMassPercentage, precision: 6);
    }

    [Theory]
    [InlineData((short)0, (short)70)]
    [InlineData((short)175, (short)0)]
    [InlineData((short)-10, (short)70)]
    public void CalculateMetrics_ThrowsOnNonPositiveDimensions(short heightCm, short weightKg)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FitnessMetricsCalculator.CalculateMetrics(
            heightCm,
            weightKg,
            new DateOnly(2000, 1, 1),
            Gender.Male,
            ActivityLevel.Sedentary,
            new DateOnly(2026, 1, 1)));
    }

    [Theory]
    [InlineData("Pass1234", "Pass1234", true)]
    [InlineData("Short1A", "Short1A", false)]
    [InlineData("nouppercase1", "nouppercase1", false)]
    [InlineData("NOLOWERCASE1", "NOLOWERCASE1", false)]
    [InlineData("NoDigitsHere", "NoDigitsHere", false)]
    [InlineData("ValidPass1", "Mismatch1", false)]
    public void PasswordPolicy_EnforcesUnified8To64CharacterRules(string pw, string confirm, bool expectedValid)
    {
        PasswordPolicyEvaluation eval = PasswordPolicy.Evaluate(pw, confirm);
        Assert.Equal(expectedValid, eval.IsValidWithConfirmation);
    }

    [Fact]
    public void PasswordPolicy_RejectsOverMaxLength64()
    {
        string tooLong = "Ab1" + new string('x', 62); // 65 chars
        Assert.False(PasswordPolicy.Evaluate(tooLong).IsValidForSingleInput);

        string exactlyMax = "Ab1" + new string('x', 61); // 64 chars
        Assert.True(PasswordPolicy.Evaluate(exactlyMax).IsValidForSingleInput);
    }

    [Theory]
    [InlineData("M001", true, 1)]
    [InlineData("m042", true, 42)]
    [InlineData("15", true, 15)]
    [InlineData("  M9  ", true, 9)]
    [InlineData("", false, 0)]
    [InlineData("M0", false, 0)]
    [InlineData("X001", false, 0)]
    public void MemberIdFormatter_ParsesAndFormatsCorrectly(string input, bool expectedSuccess, int expectedId)
    {
        bool parsed = MemberIdFormatter.TryParseMemberId(input, out int id);
        Assert.Equal(expectedSuccess, parsed);
        Assert.Equal(expectedId, id);
        Assert.Equal("M007", MemberIdFormatter.FormatMemberId(7));
        Assert.Equal("T012", MemberIdFormatter.FormatTrainerId(12));
        Assert.Equal("A001", MemberIdFormatter.FormatAdminId(1));
    }
}
