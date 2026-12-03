//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Guards;

/// <summary>
/// Provides argument guard clauses that fail fast with the caller's parameter name.
/// Guards validate method arguments; they are not model validation rules.
/// </summary>
public static class Guard {
    /// <summary>
    /// Guard clauses grouped for the <c>Guard.Against</c> call shape.
    /// </summary>
    public static class Against {
        /// <summary>
        /// Throws <see cref="ArgumentNullException"/> when <paramref name="input"/> is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The argument type.</typeparam>
        /// <param name="input">The argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-null argument.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> is <see langword="null"/>.</exception>
        [return: NotNull]
        public static T Null<T>(
            [NotNull] T? input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(input is null) {
                ThrowNull(parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="input"/> is <see langword="null"/>,
        /// empty, or white space.
        /// </summary>
        /// <param name="input">The string argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-empty argument.</returns>
        /// <exception cref="ArgumentException">Thrown when the argument is null, empty, or white space.</exception>
        [return: NotNull]
        public static string NullOrEmpty(
            [NotNull] string? input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(string.IsNullOrEmpty(input)) {
                ThrowNullOrEmpty(parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="input"/> is <see langword="null"/>,
        /// empty, or consists only of white-space characters.
        /// </summary>
        /// <param name="input">The string argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-blank argument.</returns>
        /// <exception cref="ArgumentException">Thrown when the argument is null, empty, or white space.</exception>
        [return: NotNull]
        public static string NullOrWhiteSpace(
            [NotNull] string? input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(string.IsNullOrWhiteSpace(input)) {
                ThrowNullOrWhiteSpace(parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="input"/> is <see langword="null"/>
        /// or contains no elements.
        /// </summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="input">The collection argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-empty collection.</returns>
        /// <exception cref="ArgumentException">Thrown when the collection is null or empty.</exception>
        [return: NotNull]
        public static ICollection<T> NullOrEmptyCollection<T>(
            [NotNull] ICollection<T>? input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(input is null || input.Count is 0) {
                ThrowNullOrEmptyCollection(parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentOutOfRangeException"/> when <paramref name="input"/> is outside the
        /// inclusive range between <paramref name="from"/> and <paramref name="to"/>.
        /// </summary>
        /// <typeparam name="T">The comparable value type.</typeparam>
        /// <param name="input">The argument to guard.</param>
        /// <param name="from">The inclusive lower bound.</param>
        /// <param name="to">The inclusive upper bound.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The in-range argument.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the argument is outside the range.</exception>
        public static T OutOfRange<T>(
            T input,
            T from,
            T to,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) where T : IComparable<T> {
            if(input.CompareTo(from) < 0 || input.CompareTo(to) > 0) {
                throw new ArgumentOutOfRangeException(
                    parameterName ?? nameof(input),
                    input,
                    "The argument must be within the specified inclusive range.");
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentOutOfRangeException"/> when <paramref name="input"/> is negative.
        /// </summary>
        /// <typeparam name="T">The comparable value type.</typeparam>
        /// <param name="input">The argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-negative argument.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the argument is negative.</exception>
        public static T Negative<T>(
            T input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) where T : struct, IComparable<T> {
            if(input.CompareTo(default) < 0) {
                throw new ArgumentOutOfRangeException(parameterName ?? nameof(input), input, "The argument must not be negative.");
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentOutOfRangeException"/> when <paramref name="input"/> is negative or zero.
        /// </summary>
        /// <typeparam name="T">The comparable value type.</typeparam>
        /// <param name="input">The argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The positive argument.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the argument is negative or zero.</exception>
        public static T NegativeOrZero<T>(
            T input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) where T : struct, IComparable<T> {
            if(input.CompareTo(default) <= 0) {
                throw new ArgumentOutOfRangeException(parameterName ?? nameof(input), input, "The argument must be greater than zero.");
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="input"/> equals the default value
        /// of its type.
        /// </summary>
        /// <typeparam name="T">The argument type.</typeparam>
        /// <param name="input">The argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-default argument.</returns>
        /// <exception cref="ArgumentException">Thrown when the argument equals its default value.</exception>
        public static T Default<T>(
            T input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(EqualityComparer<T>.Default.Equals(input, default!)) {
                throw new ArgumentException("The argument must not be the default value.", parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="input"/> is <see cref="Guid.Empty"/>.
        /// </summary>
        /// <param name="input">The argument to guard.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <returns>The non-empty identifier.</returns>
        /// <exception cref="ArgumentException">Thrown when the argument is <see cref="Guid.Empty"/>.</exception>
        public static Guid Empty(
            Guid input,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null) {
            if(input == Guid.Empty) {
                throw new ArgumentException("The argument must not be an empty identifier.", parameterName ?? nameof(input));
            }

            return input;
        }

        /// <summary>
        /// Throws <see cref="ArgumentException"/> when <paramref name="condition"/> is <see langword="true"/>.
        /// </summary>
        /// <param name="condition">The invalid-input condition.</param>
        /// <param name="message">The exception message.</param>
        /// <param name="parameterName">The caller argument expression, supplied by the compiler.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="condition"/> is <see langword="true"/>.</exception>
        public static void InvalidInput(
            bool condition,
            string message,
            [CallerArgumentExpression(nameof(condition))] string? parameterName = null) {
            if(condition) {
                throw new ArgumentException(message, parameterName ?? nameof(condition));
            }
        }

        [DoesNotReturn]
        private static void ThrowNull(string parameterName) =>
            throw new ArgumentNullException(parameterName);

        [DoesNotReturn]
        private static void ThrowNullOrEmpty(string parameterName) =>
            throw new ArgumentException("The argument must not be null or empty.", parameterName);

        [DoesNotReturn]
        private static void ThrowNullOrWhiteSpace(string parameterName) =>
            throw new ArgumentException("The argument must not be null, empty, or white space.", parameterName);

        [DoesNotReturn]
        private static void ThrowNullOrEmptyCollection(string parameterName) =>
            throw new ArgumentException("The collection must not be null or empty.", parameterName);
    }
}
