//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Provides fluent rules for BCL file inputs. ASP.NET Core adds the <c>IFormFile</c> overloads in
/// its integration package.
/// </summary>
public static class RuleBuilderFileExtensions {
    /// <summary>
    /// Adds an inclusive file-size rule.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The file member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="min">The inclusive minimum byte length.</param>
    /// <param name="max">The inclusive maximum byte length.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> FileSize<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        long min,
        long max,
        string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRule(new FileSizeRule<T, TValue>(
            builder.Accessor,
            static value => Files.FileValueAdapters.GetLength(value),
            min,
            max,
            message));

        return builder;
    }

    /// <summary>
    /// Adds a magic-byte signature rule for <c>byte[]</c>, <see cref="Stream"/>, or
    /// <see cref="FileInfo"/> members.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The file member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="formats">The allowed formats.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> FileSignature<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        params FileFormat[] formats) {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(formats);

        builder.AddAsyncRule(new FileSignatureRule<T, TValue>(
            builder.Accessor,
            static (value, maxBytes, cancellationToken) =>
                Files.FileValueAdapters.ReadHeaderAsync(value, maxBytes, cancellationToken),
            formats,
            message: null));

        return builder;
    }

    /// <summary>
    /// Adds an image-dimension rule for <c>byte[]</c>, <see cref="Stream"/>, or
    /// <see cref="FileInfo"/> members.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The file member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="minWidth">The inclusive minimum width.</param>
    /// <param name="maxWidth">The inclusive maximum width.</param>
    /// <param name="minHeight">The inclusive minimum height.</param>
    /// <param name="maxHeight">The inclusive maximum height.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> ImageDimensions<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int minWidth,
        int maxWidth,
        int minHeight,
        int maxHeight,
        string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddAsyncRule(new ImageDimensionsRule<T, TValue>(
            builder.Accessor,
            static (value, maxBytes, cancellationToken) =>
                Files.FileValueAdapters.ReadHeaderAsync(value, maxBytes, cancellationToken),
            minWidth,
            maxWidth,
            minHeight,
            maxHeight,
            message));

        return builder;
    }
}
