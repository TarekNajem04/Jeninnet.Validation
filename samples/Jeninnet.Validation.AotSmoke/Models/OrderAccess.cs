//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Flags used by the generated enum validation check.
/// </summary>
[Flags]
public enum OrderAccess {
    /// <summary>No access.</summary>
    None = 0,

    /// <summary>Read access.</summary>
    Read = 1,

    /// <summary>Write access.</summary>
    Write = 1 << 1,

    /// <summary>Delete access.</summary>
    Delete = 1 << 2,

    /// <summary>All access flags.</summary>
    All = Read | Write | Delete
}
