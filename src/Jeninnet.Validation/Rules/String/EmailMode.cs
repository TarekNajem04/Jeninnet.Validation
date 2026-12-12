//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Selects the email-address grammar used by <c>EmailAddress</c> and <c>[Email]</c>.
/// </summary>
public enum EmailMode {
    /// <summary>
    /// The historical simple shape: one non-empty local part, one <c>@</c>, and a dotted domain.
    /// This is the default so existing validators keep their behavior.
    /// </summary>
    Simple = 0,

    /// <summary>
    /// The WHATWG HTML5 email-input grammar. It allows a single-label domain (for example
    /// <c>user@localhost</c>) and the HTML5 local-part character set.
    /// </summary>
    Html5 = 1,

    /// <summary>
    /// Parses the value with <see cref="System.Net.Mail.MailAddress"/> and rejects display names
    /// and comments. This is a pragmatic RFC 5322 parser, not a deliverability check.
    /// </summary>
    Rfc5322 = 2
}
