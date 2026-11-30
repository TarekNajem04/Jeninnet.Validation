//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack;

internal static class ReferencePrefixRule {
    internal const string Prefix = "JIN-";

    internal static string CreateMessage(string prefix) => $"Reference must start with '{prefix}'.";
}
