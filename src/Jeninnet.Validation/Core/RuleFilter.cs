//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Core;

/// <summary>
/// Applies rule-set, member, and custom-selector filters to validation rule collections.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
internal static class RuleFilter<T> {
    private const string DEFAULT_RULE_SET_NAME = "default";

    /// <summary>
    /// Selects rules that match the active rule sets, member filters, and custom selector.
    /// </summary>
    /// <typeparam name="TRule">The rule type being filtered.</typeparam>
    /// <param name="rules">The candidate rules.</param>
    /// <param name="ruleSets">The requested rule sets, or <see langword="null"/> for default selection.</param>
    /// <param name="filter">The per-call filter.</param>
    /// <param name="memberPath">The current member path used for member-pattern matching.</param>
    /// <param name="context">The validation context.</param>
    /// <returns>The rules that should execute.</returns>
    internal static TRule[] Select<TRule>(
        TRule[] rules,
        IEnumerable<string>? ruleSets,
        ValidationFilter filter,
        string memberPath,
        in ValidationContext<T> context) where TRule : class {
        var hasRuleSets = ruleSets?.Any() == true;
        var hasExcludedRuleSets = filter.ExcludeRuleSets is { Count: > 0 };
        var hasIncludedProperties = filter.IncludeProperties is not null;
        var hasExcludedProperties = filter.ExcludeProperties is { Count: > 0 };

        if(!hasRuleSets && !hasExcludedRuleSets && !hasIncludedProperties && !hasExcludedProperties && filter.Selector is null) {
            return rules;
        }

        var includedRuleSets = hasRuleSets
            ? new HashSet<string>(ruleSets!, StringComparer.OrdinalIgnoreCase)
            : null;
        var excludedRuleSets = hasExcludedRuleSets
            ? new HashSet<string>(filter.ExcludeRuleSets!, StringComparer.OrdinalIgnoreCase)
            : null;
        var selected = new List<TRule>(rules.Length);

        foreach(var rule in rules) {
            if(!IsIncludedByRuleSet(rule, includedRuleSets, filter.IncludeAllRuleSets)) {
                continue;
            }

            if(IsExcludedByRuleSet(rule, excludedRuleSets)) {
                continue;
            }

            if(!IsIncludedByMember(rule, memberPath, filter.IncludeProperties)) {
                continue;
            }

            if(IsExcludedByMember(rule, memberPath, filter.ExcludeProperties)) {
                continue;
            }

            if(!IsSelectedBySelector(rule, memberPath, filter.Selector, in context)) {
                continue;
            }

            selected.Add(rule);
        }

        return [.. selected];
    }

    private static bool IsIncludedByRuleSet<TRule>(
        TRule rule,
        HashSet<string>? includedRuleSets,
        bool includeAllRuleSets) where TRule : class {
        if(includeAllRuleSets || includedRuleSets is null) {
            return true;
        }

        return (rule is RuleSetRule<T> includedSet && includedSet.Names.Any(includedRuleSets.Contains)) ||
               (includedRuleSets.Contains(DEFAULT_RULE_SET_NAME) && rule is not RuleSetRule<T>);
    }

    private static bool IsExcludedByRuleSet<TRule>(
        TRule rule,
        HashSet<string>? excludedRuleSets) where TRule : class {
        if(excludedRuleSets is null) {
            return false;
        }

        return (rule is RuleSetRule<T> excludedSet && excludedSet.Names.Any(excludedRuleSets.Contains)) ||
               (excludedRuleSets.Contains(DEFAULT_RULE_SET_NAME) && rule is not RuleSetRule<T>);
    }

    private static bool IsIncludedByMember<TRule>(
        TRule rule,
        string memberPath,
        IReadOnlyCollection<string>? includeProperties) where TRule : class {
        if(includeProperties is null) {
            return true;
        }

        return rule is IValidationMemberRule includedMember &&
               includedMember.MemberName is { } includedName &&
               MatchesInclude(memberPath, includedName, includeProperties);
    }

    private static bool IsExcludedByMember<TRule>(
        TRule rule,
        string memberPath,
        IReadOnlyCollection<string>? excludeProperties) where TRule : class {
        if(excludeProperties is null) {
            return false;
        }

        return rule is IValidationMemberRule excludedMember &&
               excludedMember.MemberName is { } excludedName &&
               MatchesExclude(memberPath, excludedName, excludeProperties);
    }

    private static bool IsSelectedBySelector<TRule>(
        TRule rule,
        string memberPath,
        IValidatorSelector? selector,
        in ValidationContext<T> context) where TRule : class {
        if(selector is null) {
            return true;
        }

        var ruleMemberName = rule is IValidationMemberRule selectedMember &&
                             selectedMember.MemberName is { Length: > 0 } selectedName
            ? CombineMemberPath(memberPath, selectedName)
            : memberPath;

        return selector.CanExecute(ValidatorRuleSelection.GetDescriptor(rule), ruleMemberName, context);
    }

    private static bool MatchesInclude(
        string memberPath,
        string memberName,
        IReadOnlyCollection<string> patterns) {
        var path = NormalizePath(CombineMemberPath(memberPath, memberName));

        foreach(var pattern in patterns) {
            var normalized = NormalizePath(pattern);

            if(normalized.Length is 0) {
                continue;
            }

            if(path.Equals(normalized, StringComparison.Ordinal) ||
               path.StartsWith(normalized + ".", StringComparison.Ordinal) ||
               normalized.StartsWith(path + ".", StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesExclude(
        string memberPath,
        string memberName,
        IReadOnlyCollection<string> patterns) {
        var path = NormalizePath(CombineMemberPath(memberPath, memberName));

        foreach(var pattern in patterns) {
            var normalized = NormalizePath(pattern);

            if(normalized.Length is 0) {
                continue;
            }

            if(path.Equals(normalized, StringComparison.Ordinal) ||
               path.StartsWith(normalized + ".", StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    private static string CombineMemberPath(string memberPath, string memberName) =>
        string.IsNullOrEmpty(memberPath) ? memberName : $"{memberPath}.{memberName}";

    private static string NormalizePath(string path) {
        if(path.IndexOf('[') < 0) {
            return path;
        }

        var builder = new StringBuilder(path.Length);
        var inIndexer = false;

        foreach(var character in path) {
            if(character is '[') {
                inIndexer = true;
                continue;
            }

            if(character is ']') {
                inIndexer = false;
                continue;
            }

            if(!inIndexer) {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
