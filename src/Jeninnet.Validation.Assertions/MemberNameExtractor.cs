//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using System.Linq.Expressions;

namespace Jeninnet.Validation.Assertions;

/// <summary>
/// Extracts a dotted member path from a simple member-access expression such as
/// <c>x =&gt; x.Address.Street</c>. Indexers are not supported; use the string-based
/// overloads for collection elements (e.g. <c>"Orders[0].Name"</c>).
/// </summary>
internal static class MemberNameExtractor {
    public static string GetMemberName<T, TProperty>(Expression<Func<T, TProperty>> expression) {
        ArgumentNullException.ThrowIfNull(expression);

        var memberName = Extract(expression.Body);
        if(string.IsNullOrWhiteSpace(memberName)) {
            throw new ArgumentException("The expression must be a simple member access such as 'x => x.Property'.", nameof(expression));
        }

        return memberName;
    }

    private static string Extract(Expression expression) {
        switch(expression) {
            case MemberExpression member:
                var prefix = member.Expression is null ? string.Empty : Extract(member.Expression);
                return string.IsNullOrEmpty(prefix)
                    ? member.Member.Name
                    : $"{prefix}.{member.Member.Name}";

            case UnaryExpression unary when unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked:
                return Extract(unary.Operand);

            default:
                return string.Empty;
        }
    }
}
