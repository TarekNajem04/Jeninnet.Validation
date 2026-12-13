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
        var includePatterns = filter.IncludeProperties is { } includeProperties
            ? ParsePatterns(includeProperties)
            : null;
        var excludePatterns = filter.ExcludeProperties is { } excludeProperties
            ? ParsePatterns(excludeProperties)
            : null;
        var hasIncludedProperties = includePatterns is not null;
        var hasExcludedProperties = excludePatterns is { Length: > 0 };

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
        var selection = new SelectionState(
            memberPath,
            includedRuleSets,
            excludedRuleSets,
            includePatterns,
            excludePatterns,
            filter,
            context);

        foreach(var rule in rules) {
            if(!ShouldInclude(rule, in selection)) {
                continue;
            }

            selected.Add(rule);
        }

        return [.. selected];
    }

    private static bool ShouldInclude<TRule>(TRule rule, in SelectionState selection) where TRule : class {
        var context = selection.Context;

        return IsIncludedByRuleSet(rule, selection.IncludedRuleSets, selection.Filter.IncludeAllRuleSets) &&
               !IsExcludedByRuleSet(rule, selection.ExcludedRuleSets) &&
               IsIncludedByMember(rule, selection.MemberPath, selection.IncludePatterns) &&
               !IsExcludedByMember(rule, selection.MemberPath, selection.ExcludePatterns) &&
               IsSelectedBySelector(rule, selection.MemberPath, selection.Filter.Selector, in context);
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
        PathPattern[]? includePatterns) where TRule : class {
        if(includePatterns is null) {
            return true;
        }

        return rule is IValidationMemberRule includedMember &&
               includedMember.MemberName is { } includedName &&
               MatchesInclude(memberPath, includedName, includePatterns);
    }

    private static bool IsExcludedByMember<TRule>(
        TRule rule,
        string memberPath,
        PathPattern[]? excludePatterns) where TRule : class {
        if(excludePatterns is null || excludePatterns.Length is 0) {
            return false;
        }

        return rule is IValidationMemberRule excludedMember &&
               excludedMember.MemberName is { } excludedName &&
               MatchesExclude(memberPath, excludedName, excludePatterns);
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
        PathPattern[] patterns) {
        var path = ParsePath(CombineMemberPath(memberPath, memberName));

        return patterns.Any(pattern => pattern.Matches(path, forInclude: true));
    }

    private static bool MatchesExclude(
        string memberPath,
        string memberName,
        PathPattern[] patterns) {
        var path = ParsePath(CombineMemberPath(memberPath, memberName));

        return patterns.Any(pattern => pattern.Matches(path, forInclude: false));
    }

    private static string CombineMemberPath(string memberPath, string memberName) =>
        string.IsNullOrEmpty(memberPath) ? memberName : $"{memberPath}.{memberName}";

    private static PathPattern[] ParsePatterns(IEnumerable<string> patterns) {
        var parsed = new List<PathPattern>();

        foreach(var pattern in patterns) {
            if(string.IsNullOrWhiteSpace(pattern)) {
                continue;
            }

            parsed.Add(new PathPattern(ParsePath(pattern)));
        }

        return [.. parsed];
    }

    /// <summary>
    /// Parses a member path into member/indexer steps. Indexer content is kept verbatim so
    /// <c>Lines[2]</c>, <c>Lines[id-1]</c>, and <c>Orders["A-100"]</c> stay distinguishable;
    /// <c>[]</c> and <c>[*]</c> are wildcards.
    /// </summary>
    /// <param name="path">The member path to parse.</param>
    private static PathStep[] ParsePath(string path) {
        var steps = new List<PathStep>();
        var index = 0;

        while(index < path.Length) {
            if(path[index] is '.') {
                index++;
                continue;
            }

            var nameStart = index;

            while(index < path.Length && path[index] is not ('.' or '[')) {
                index++;
            }

            var name = path[nameStart..index];
            string? indexer = null;

            if(index < path.Length && path[index] is '[') {
                indexer = ReadIndexer(path, ref index);
            }

            if(name.Length > 0) {
                steps.Add(new PathStep(name, indexer));
            }
        }

        return [.. steps];
    }

    private static string ReadIndexer(string path, ref int index) {
        index++; // '['
        var builder = new StringBuilder();
        var quoted = false;

        while(index < path.Length) {
            var character = path[index];

            // Dictionary keys escape backslashes and quotes; keep the escaped pair together so a
            // quoted ']' cannot terminate the indexer early.
            if(character is '\\' && quoted && index + 1 < path.Length) {
                builder.Append(character).Append(path[index + 1]);
                index += 2;
                continue;
            }

            if(character is '"') {
                quoted = !quoted;
                builder.Append(character);
                index++;
                continue;
            }

            if(character is ']' && !quoted) {
                index++;
                break;
            }

            builder.Append(character);
            index++;
        }

        return builder.ToString();
    }

    private readonly record struct PathStep(string Name, string? Indexer);

    private readonly record struct SelectionState(
        string MemberPath,
        HashSet<string>? IncludedRuleSets,
        HashSet<string>? ExcludedRuleSets,
        PathPattern[]? IncludePatterns,
        PathPattern[]? ExcludePatterns,
        ValidationFilter Filter,
        ValidationContext<T> Context);

    private sealed class PathPattern(PathStep[] steps) {
        private readonly PathStep[] _steps = steps;

        private static bool IsWildcard(string indexer) =>
            indexer.Length is 0 || string.Equals(indexer, "*", StringComparison.Ordinal);

        public bool Matches(PathStep[] path, bool forInclude) =>
            MatchesPrefix(path, _steps, forInclude);

        private static bool MatchesPrefix(
            ReadOnlySpan<PathStep> path,
            ReadOnlySpan<PathStep> pattern,
            bool forInclude) {
            var pathIndex = 0;
            var patternIndex = 0;

            while(pathIndex < path.Length && patternIndex < pattern.Length) {
                var pathStep = path[pathIndex];
                var patternStep = pattern[patternIndex];

                if(!string.Equals(pathStep.Name, patternStep.Name, StringComparison.Ordinal)) {
                    return false;
                }

                if(!IndexerMatches(pathStep, patternStep, forInclude)) {
                    return false;
                }

                pathIndex++;
                patternIndex++;
            }

            if(pathIndex == path.Length && patternIndex == pattern.Length) {
                return true;
            }

            // A path that ends first is an ancestor container: include it, never exclude it.
            // A pattern that ends first is a selected subtree: both include and exclude match it.
            return pathIndex != path.Length || forInclude;
        }

        private static bool IndexerMatches(PathStep pathStep, PathStep patternStep, bool forInclude) {
            if(patternStep.Indexer is null || IsWildcard(patternStep.Indexer)) {
                return true;
            }

            if(pathStep.Indexer is null) {
                // The path is the collection/object container (for example the ForEach rule
                // itself). Include it so the selected leaf can be reached, but never exclude it:
                // the other indices must still validate.
                return forInclude;
            }

            return string.Equals(pathStep.Indexer, patternStep.Indexer, StringComparison.Ordinal);
        }
    }
}
