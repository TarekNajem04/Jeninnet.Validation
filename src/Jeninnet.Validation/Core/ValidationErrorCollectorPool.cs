//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Core;

/// <summary>
/// Pools <see cref="ValidationErrorCollector"/> instances per thread to reduce allocations on the
/// validation hot path. Collectors are cleared before being returned to the pool.
/// </summary>
internal static class ValidationErrorCollectorPool {
    [ThreadStatic]
    private static ValidationErrorCollector? _cachedCollector;

    /// <summary>
    /// Rents a collector from the thread-local pool, or creates one when the pool is empty.
    /// </summary>
    /// <returns>A cleared collector ready for use.</returns>
    internal static ValidationErrorCollector Rent() {
        var collector = _cachedCollector;
        if(collector is not null) {
            _cachedCollector = null;
            return collector;
        }

        return [];
    }

    /// <summary>
    /// Clears and returns a collector to the thread-local pool.
    /// </summary>
    /// <param name="collector">The collector to return.</param>
    internal static void Return(ValidationErrorCollector collector) {
        collector.Clear();
        _cachedCollector = collector;
    }
}
