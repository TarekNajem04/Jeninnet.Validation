# Jeninnet.Validation templates

## `jeninnet-validator`

Creates a class library with a sample `Customer` model and a fluent `CustomerValidator`.

```bash
dotnet new install ./templates/jeninnet-validator
dotnet new jeninnet-validator -n MyCompany.Validation -o src/MyCompany.Validation
```

The generated project references `Jeninnet.Validation` `1.0.0-preview.3` and targets .NET 10.
Restore works once the preview package is available from your configured feed.

To uninstall the template:

```bash
dotnet new uninstall Jeninnet.Validation.ValidatorTemplate
```

The template is intentionally small: it gives a compiling starting point, not a full solution.
Add the generated project to your solution and replace the sample model/rules with your own.

## `jeninnet-rulepack`

Creates a reusable rule pack with generator wiring, a generated validator and fluent parity
validator, a custom attribute and compile-time rule factory, namespaced message keys, culture
resources, public API baselines, tests, and a separate consumer sample.

```bash
dotnet new install ./templates/jeninnet-rulepack
dotnet new jeninnet-rulepack -n MyCompany.Validation -o src/MyCompany.Validation \
  --productVersion 1.0.0-preview.3 \
  --repositoryUrl https://github.com/your-org/your-repository
```

The generated pack targets .NET 10, sets `IsAotCompatible`, and uses compile-time registration only.
It does not publish a package or add a feed. Restore requires a configured feed that can resolve the
`Jeninnet.Validation` version passed to `--productVersion`.

To uninstall the template:

```bash
dotnet new uninstall Jeninnet.Validation.RulePackTemplate
```

See the [rule-pack guide](../docs/en/02-guides/25-rule-packs.md) for the full authoring and
consumption contract.

## Requirements

- .NET 10 SDK.
- A configured NuGet feed that can resolve `Jeninnet.Validation` `1.0.0-preview.3`.

## Related

- [Installation guide](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/01-getting-started/02-installation.md)
- [Fluent authoring](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/02-guides/01-fluent-authoring.md)
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md)

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
