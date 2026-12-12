//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Shared calendar-age math for the minimum-age and maximum-age rules. Keeping one implementation
/// prevents fluent and generated validators from drifting on boundaries or leap days.
/// </summary>
internal static class AgeRuleSupport {
    /// <summary>
    /// Ensures that the closed generic value type is one of the supported date shapes.
    /// </summary>
    /// <typeparam name="TValue">The member value type.</typeparam>
    /// <exception cref="NotSupportedException">The type is not a supported date shape.</exception>
    public static void EnsureSupported<TValue>() {
        var type = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

        if(type != typeof(DateOnly) && type != typeof(DateTime) && type != typeof(DateTimeOffset)) {
            throw new NotSupportedException(
                "Age rules support DateOnly, DateTime, and DateTimeOffset, including nullable " +
                $"variants; '{typeof(TValue)}' is not supported.");
        }
    }

    /// <summary>
    /// Extracts the calendar date used for age calculation.
    /// </summary>
    /// <typeparam name="TValue">The member value type.</typeparam>
    /// <param name="value">The member value; must not be null.</param>
    /// <param name="date">The extracted date.</param>
    /// <returns><see langword="true"/> when the value is a supported date shape.</returns>
    public static bool TryGetDate<TValue>(TValue value, out DateOnly date) {
        switch(value) {
            case DateOnly dateOnly:
                date = dateOnly;
                return true;
            case DateTime dateTime:
                // Local values are converted to UTC to match the library's relative-date policy;
                // Unspecified values are treated as a calendar date without conversion.
                date = DateOnly.FromDateTime(
                    dateTime.Kind is DateTimeKind.Local ? dateTime.ToUniversalTime() : dateTime);
                return true;
            case DateTimeOffset dateTimeOffset:
                date = DateOnly.FromDateTime(dateTimeOffset.UtcDateTime);
                return true;
            default:
                date = default;
                return false;
        }
    }

    /// <summary>
    /// Resolves the current UTC date from the context service provider, falling back to the system
    /// clock. The engine never resolves services itself; this mirrors the relative-date rules.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="context">The validation context.</param>
    /// <returns>The current UTC date.</returns>
    public static DateOnly Today<T>(in ValidationContext<T> context) {
        var provider = (TimeProvider?)context.ServiceProvider?.GetService(typeof(TimeProvider)) ??
                       TimeProvider.System;

        return DateOnly.FromDateTime(provider.GetUtcNow().UtcDateTime);
    }

    /// <summary>
    /// Calculates completed calendar years between two dates.
    /// </summary>
    /// <param name="birthDate">The birth date.</param>
    /// <param name="today">The reference date.</param>
    /// <returns>The completed age in years.</returns>
    /// <remarks>
    /// The comparison uses <c>today.AddYears(-age)</c>, so a February 29 birthday is observed on
    /// March 1 in non-leap years. This is the stricter reading for minimum-age checks.
    /// </remarks>
    public static int CalculateAge(DateOnly birthDate, DateOnly today) {
        var age = today.Year - birthDate.Year;

        if(birthDate > today.AddYears(-age)) {
            age--;
        }

        return age;
    }

    /// <summary>
    /// Applies the <c>IncludeToday</c> policy by moving the reference date one day back when the
    /// birthday itself must not count as reaching the age.
    /// </summary>
    /// <param name="today">The actual reference date.</param>
    /// <param name="includeToday">Whether the birthday itself counts.</param>
    /// <returns>The effective reference date.</returns>
    public static DateOnly EffectiveToday(DateOnly today, bool includeToday) =>
        includeToday ? today : today.AddDays(-1);
}
