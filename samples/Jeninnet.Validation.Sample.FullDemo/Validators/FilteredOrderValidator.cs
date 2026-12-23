//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Demonstrates <c>Where</c> and <c>WhereAsync</c> filters over a collection.</summary>
internal sealed class FilteredOrderValidator : Validator<Order>
{
    protected override void Configure(ValidatorRuleBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static o => o.Lines, nameof(Order.Lines))
            .ForEach((IAsyncValidator<OrderLine>)new AsyncOrderLineValidator())
            .Where(static line => line.Quantity > 0)
            .WhereAsync(static (line, _) => new ValueTask<bool>(line.UnitPrice > 0m));
    }
}
