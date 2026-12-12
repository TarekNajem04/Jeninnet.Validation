//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AspNetCore;

/// <summary>
/// File-upload fluent rules for <c>IFormFile</c> members. BCL inputs use
/// <see cref="RuleBuilderFileExtensions"/>.
/// </summary>
public static class FormFileRuleBuilderExtensions {
    /// <summary>
    /// Adds an inclusive file-size rule for a form file.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="min">The inclusive minimum byte length.</param>
    /// <param name="max">The inclusive maximum byte length.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, IFormFile?> FileSize<T>(
        this IRuleBuilder<T, IFormFile?> builder,
        long min,
        long max,
        string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRule(new FileSizeRule<T, IFormFile?>(
            builder.Accessor,
            static value => value?.Length,
            min,
            max,
            message));

        return builder;
    }

    /// <summary>
    /// Adds a declared-content-type rule for a form file.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="contentTypes">The allowed media types; <c>type/*</c> wildcards are supported.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, IFormFile?> ContentType<T>(
        this IRuleBuilder<T, IFormFile?> builder,
        params string[] contentTypes) {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(contentTypes);

        builder.AddRule(new ContentTypeRule<T, IFormFile?>(
            builder.Accessor,
            static value => value?.ContentType,
            contentTypes,
            allowMissing: false,
            message: null));

        return builder;
    }

    /// <summary>
    /// Adds a declared-content-type rule with an explicit missing-type policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="contentTypes">The allowed media types.</param>
    /// <param name="allowMissing">Whether a missing declared type passes.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, IFormFile?> ContentType<T>(
        this IRuleBuilder<T, IFormFile?> builder,
        IEnumerable<string> contentTypes,
        bool allowMissing,
        string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(contentTypes);

        builder.AddRule(new ContentTypeRule<T, IFormFile?>(
            builder.Accessor,
            static value => value?.ContentType,
            contentTypes,
            allowMissing,
            message));

        return builder;
    }

    /// <summary>
    /// Adds a magic-byte signature rule for a form file.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="formats">The allowed formats.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, IFormFile?> FileSignature<T>(
        this IRuleBuilder<T, IFormFile?> builder,
        params FileFormat[] formats) {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(formats);

        builder.AddAsyncRule(new FileSignatureRule<T, IFormFile?>(
            builder.Accessor,
            static (value, maxBytes, cancellationToken) =>
                FileHeaderReaders.ReadFormFileAsync(value, maxBytes, cancellationToken),
            formats,
            message: null));

        return builder;
    }

    /// <summary>
    /// Adds an image-dimension rule for a form file.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="minWidth">The inclusive minimum width.</param>
    /// <param name="maxWidth">The inclusive maximum width.</param>
    /// <param name="minHeight">The inclusive minimum height.</param>
    /// <param name="maxHeight">The inclusive maximum height.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, IFormFile?> ImageDimensions<T>(
        this IRuleBuilder<T, IFormFile?> builder,
        int minWidth,
        int maxWidth,
        int minHeight,
        int maxHeight,
        string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddAsyncRule(new ImageDimensionsRule<T, IFormFile?>(
            builder.Accessor,
            static (value, maxBytes, cancellationToken) =>
                FileHeaderReaders.ReadFormFileAsync(value, maxBytes, cancellationToken),
            minWidth,
            maxWidth,
            minHeight,
            maxHeight,
            message));

        return builder;
    }
}
