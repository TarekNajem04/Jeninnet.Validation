//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a date member represents a person who is at least a configured number of completed
/// calendar years old.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The date member type; nullable variants are supported.</typeparam>
/// <remarks>
/// The reference date is a fixed <c>asOf</c> date when supplied, otherwise the current UTC date from
/// <see cref="TimeProvider"/> resolved through the validation context. A February 29 birthday is
/// observed on March 1 in non-leap years. A future birth date is invalid; a <see langword="null"/>
/// value passes.
/// </remarks>
public sealed class MinimumAgeRule<T, TValue> : SyncValidateRule<T, TValue> {
    private readonly int _years;
    private readonly DateOnly? _asOf;
    private readonly bool _includeToday;

    /// <summary>
    /// Initializes a new instance of the <see cref="MinimumAgeRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor to extract the date value.</param>
    /// <param name="years">The minimum age in completed years; must be non-negative.</param>
    /// <param name="asOf">An optional fixed reference date; when null, the current UTC date is used.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="years"/> is negative.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public MinimumAgeRule(
        IPropertyAccessor<T, TValue> accessor,
        int years,
        DateOnly? asOf,
        bool includeToday,
        string? message,
        string? messageKey = ValidationMessageKeys.MINIMUM_AGE)
        : base(accessor, message, messageKey) {
        AgeRuleSupport.EnsureSupported<TValue>();

        _years = years >= 0
            ? years
            : throw new ArgumentOutOfRangeException(nameof(years), years, "Age years must be non-negative.");
        _asOf = asOf;
        _includeToday = includeToday;
    }

    /// <inheritdoc />
    protected override void ValidateValue(
        TValue value,
        in ValidationContext<T> context,
        ValidationErrorCollector errors) {
        if(value is null) {
            return;
        }

        if(!AgeRuleSupport.TryGetDate(value, out var birthDate)) {
            return;
        }

        var today = _asOf ?? AgeRuleSupport.Today(context);
        var effectiveToday = AgeRuleSupport.EffectiveToday(today, _includeToday);

        if(birthDate > today ||
           AgeRuleSupport.CalculateAge(birthDate, effectiveToday) < _years) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) =>
        new MessageParameterDictionary(ruleParameterCount: 2) {
            { "0", _years },
            { "Years", _years }
        };

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() {
        var parameters = new Dictionary<string, object?>(3, StringComparer.Ordinal) {
            { "Years", _years },
            { "IncludeToday", _includeToday }
        };

        if(_asOf is { } asOf) {
            parameters["AsOf"] = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return parameters;
    }
}
