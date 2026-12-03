//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Shared helpers for collection element validation rules.
/// </summary>
internal static class ForEachRuleHelper {
    /// <summary>
    /// Adds context-validator errors with collection path and option mapping applied.
    /// </summary>
    /// <typeparam name="T">The parent type.</typeparam>
    /// <typeparam name="TChild">The child element type.</typeparam>
    /// <param name="errors">The error collector.</param>
    /// <param name="result">The child validation result.</param>
    /// <param name="childContext">The child validation context.</param>
    /// <param name="currentIndex">The collection index.</param>
    /// <param name="context">The parent validation context.</param>
    /// <param name="options">The rule option overrides.</param>
    internal static void AddContextErrors<T, TChild>(
        ValidationErrorCollector errors,
        ValidationResult result,
        ValidationContext<TChild> childContext,
        int currentIndex,
        in ValidationContext<T> context,
        RuleOptionOverrides options) =>
        ValidationErrorPath.AddRange(
            errors,
            result,
            childContext.MemberPath,
            options.HasAny ? options : null,
            currentIndex,
            context.Instance,
            context);

    /// <summary>
    /// Maps child validator errors into the parent collection element path.
    /// </summary>
    /// <typeparam name="T">The parent type.</typeparam>
    /// <typeparam name="TChild">The child element type.</typeparam>
    /// <param name="childContext">The child validation context.</param>
    /// <param name="result">The child validation result.</param>
    /// <param name="errors">The error collector.</param>
    /// <param name="collectionIndex">The collection index.</param>
    /// <param name="parentContext">The parent validation context.</param>
    /// <param name="options">The rule option overrides.</param>
    internal static void AddErrors<T, TChild>(
        ValidationContext<TChild> childContext,
        ValidationResult result,
        ValidationErrorCollector errors,
        int collectionIndex,
        in ValidationContext<T> parentContext,
        RuleOptionOverrides options) {
        if(result.IsValid) {
            return;
        }

        for(var i = 0; i < result.Errors.Count; i++) {
            var error = result.Errors[i];
            var memberName = string.IsNullOrEmpty(error.MemberName)
                ? childContext.MemberPath
                : $"{childContext.MemberPath}.{error.MemberName}";

            var parameters = error.MessageParameters is null
                ? []
                : new Dictionary<string, object>(error.MessageParameters);

            if(!parameters.ContainsKey(MessageParameterNames.CollectionIndex)) {
                parameters[MessageParameterNames.CollectionIndex] = collectionIndex;
            }

            var mapped = ValidationErrorPath.WithMemberPath(
                new ValidationError(
                    memberName,
                    error.MessageId,
                    messageKey: error.MessageKey,
                    messageParameters: parameters,
                    message: error.Message,
                    errorCode: error.ErrorCode,
                    severity: error.Severity,
                    customState: error.CustomState) {
                    MessageIsAuthored = error.MessageIsAuthored
                },
                memberName);

            errors.Add(options.HasAny ? options.Apply(mapped, parentContext.Instance, parentContext) : mapped);
        }
    }
}
