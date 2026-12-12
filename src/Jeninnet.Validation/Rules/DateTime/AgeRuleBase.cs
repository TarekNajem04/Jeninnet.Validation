//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Shared implementation for calendar-age rules. Holds the reference date, the birthday policy, and
/// the metadata so the minimum-age and maximum-age rules stay behaviorally aligned.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The date member type; nullable variants are supported.</typeparam>
public abstract class AgeRuleBase<T, TValue> : SyncValidateRule<T, TValue> {
    private readonly DateOnly? _asOf;
    private readonly bool _includeToday;

    /// <summary>
    /// Initializes a new instance of the <see cref="AgeRuleBase{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor to extract the date value.</param>
    /// <param name="years">The age in completed years; must be non-negative.</param>
    /// <param name="asOf">An optional fixed reference date; when null, the current UTC date is used.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="years"/> is negative.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    protected AgeRuleBase(
        IPropertyAccessor<T, TValue> accessor,
        int years,
        DateOnly? asOf,
        bool includeToday,
        string? message,
        string? messageKey)
        : base(accessor, message, messageKey) {
        AgeRuleSupport.EnsureSupported<TValue>();

        Years = years >= 0
            ? years
            : throw new ArgumentOutOfRangeException(nameof(years), years, "Age years must be non-negative.");
        _asOf = asOf;
        _includeToday = includeToday;
    }

    /// <summary>
    /// Gets the configured age in completed years.
    /// </summary>
    protected int Years { get; }

    /// <summary>
    /// Determines whether the calculated age satisfies the rule.
    /// </summary>
    /// <param name="age">The completed calendar age.</param>
    /// <returns><see langword="true"/> when the rule is satisfied.</returns>
    protected abstract bool IsSatisfied(int age);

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
        var age = AgeRuleSupport.CalculateAge(birthDate, effectiveToday);

        if(birthDate > today || !IsSatisfied(age)) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) =>
        new MessageParameterDictionary(ruleParameterCount: 2) {
            { "0", Years },
            { "Years", Years }
        };

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() {
        var parameters = new Dictionary<string, object?>(3, StringComparer.Ordinal) {
            { "Years", Years },
            { "IncludeToday", _includeToday }
        };

        if(_asOf is { } asOf) {
            parameters["AsOf"] = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return parameters;
    }
}
