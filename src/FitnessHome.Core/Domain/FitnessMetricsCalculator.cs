using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Domain;

public sealed record BodyCompositionMetrics(
    int DailyCalorieNeeds,
    double BodyFatPercentage,
    double LeanBodyMassPercentage,
    int BasalMetabolicRate = 0,
    double BodyMassIndex = 0.0);

/// <summary>
/// Pure physiological calculations used on the gym floor for Mifflin-St Jeor BMR/TDEE
/// and Deurenberg BMI-based body fat and lean body mass estimates.
/// </summary>
public static class FitnessMetricsCalculator
{
    public const short MinRealisticHeightCm = 80;
    public const short MaxRealisticHeightCm = 250;
    public const short MinRealisticWeightKg = 25;
    public const short MaxRealisticWeightKg = 300;
    public const short MinCalorieGoal = 800;
    public const short MaxCalorieGoal = 8000;

    public static int CalculateAge(DateOnly dateOfBirth, DateOnly referenceDate)
    {
        int age = referenceDate.Year - dateOfBirth.Year;
        if (dateOfBirth > referenceDate.AddYears(-age))
        {
            age--;
        }

        return Math.Max(0, age);
    }

    public static double CalculateBmr(
        short heightCm,
        short weightKg,
        DateOnly dateOfBirth,
        Gender gender,
        DateOnly referenceDate)
    {
        ValidatePositiveMeasurements(heightCm, weightKg);

        int age = CalculateAge(dateOfBirth, referenceDate);
        double genderOffset = gender == Gender.Male ? 5.0 : -161.0;

        return (10.0 * weightKg) + (6.25 * heightCm) - (5.0 * age) + genderOffset;
    }

    public static double CalculateBmi(short heightCm, short weightKg)
    {
        ValidatePositiveMeasurements(heightCm, weightKg);

        double heightMeters = heightCm / 100.0;
        return weightKg / (heightMeters * heightMeters);
    }

    public static double CalculateTdeeCalories(
        short heightCm,
        short weightKg,
        DateOnly dateOfBirth,
        Gender gender,
        ActivityLevel activityLevel,
        DateOnly referenceDate)
    {
        double bmr = CalculateBmr(heightCm, weightKg, dateOfBirth, gender, referenceDate);

        double multiplier = activityLevel switch
        {
            ActivityLevel.Sedentary => 1.2,
            ActivityLevel.LightlyActive => 1.375,
            ActivityLevel.ModeratelyActive => 1.55,
            ActivityLevel.VeryActive => 1.725,
            ActivityLevel.SuperActive => 1.9,
            _ => 1.2
        };

        return bmr * multiplier;
    }

    public static double CalculateBodyFatPercentage(
        short heightCm,
        short weightKg,
        DateOnly dateOfBirth,
        Gender gender,
        DateOnly referenceDate)
    {
        ValidatePositiveMeasurements(heightCm, weightKg);

        int age = CalculateAge(dateOfBirth, referenceDate);
        double bmi = CalculateBmi(heightCm, weightKg);
        double genderFactor = gender == Gender.Male ? 1.0 : 0.0;

        double rawBfp = (1.20 * bmi) + (0.23 * age) - (10.8 * genderFactor) - 5.4;
        return Math.Clamp(rawBfp, 0.0, 100.0);
    }

    public static double CalculateLeanBodyMassPercentage(double bodyFatPercentage)
    {
        double clampedBfp = Math.Clamp(bodyFatPercentage, 0.0, 100.0);
        return 100.0 - clampedBfp;
    }

    public static BodyCompositionMetrics CalculateMetrics(
        short heightCm,
        short weightKg,
        DateOnly dateOfBirth,
        Gender gender,
        ActivityLevel activityLevel,
        DateOnly referenceDate)
    {
        double bmr = CalculateBmr(heightCm, weightKg, dateOfBirth, gender, referenceDate);
        double bmi = CalculateBmi(heightCm, weightKg);
        double tdee = CalculateTdeeCalories(heightCm, weightKg, dateOfBirth, gender, activityLevel, referenceDate);
        double bfp = CalculateBodyFatPercentage(heightCm, weightKg, dateOfBirth, gender, referenceDate);
        double lbm = CalculateLeanBodyMassPercentage(bfp);

        return new BodyCompositionMetrics(
            DailyCalorieNeeds: Math.Max(0, (int)Math.Round(tdee, MidpointRounding.AwayFromZero)),
            BodyFatPercentage: bfp,
            LeanBodyMassPercentage: lbm,
            BasalMetabolicRate: Math.Max(0, (int)Math.Round(bmr, MidpointRounding.AwayFromZero)),
            BodyMassIndex: Math.Round(bmi, 1, MidpointRounding.AwayFromZero));
    }

    private static void ValidatePositiveMeasurements(short heightCm, short weightKg)
    {
        if (heightCm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(heightCm), "Height must be greater than zero.");
        }

        if (weightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weightKg), "Weight must be greater than zero.");
        }
    }
}
