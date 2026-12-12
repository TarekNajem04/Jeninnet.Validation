//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Fluent;

internal sealed class DictionaryLine {
    public string? Name { get; set; }

    public bool Ignore { get; set; }
}

file sealed class DictionaryLineValidator : Validator<DictionaryLine> {
    protected override void Configure(ValidatorRuleBuilder<DictionaryLine> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Name, nameof(DictionaryLine.Name)).NotEmpty();
    }
}

internal sealed class DictionaryShapesModel {
    public Dictionary<string, DictionaryLine>? Concrete { get; set; }
    public IDictionary<string, DictionaryLine>? Mutable { get; set; }
    public IReadOnlyDictionary<string, DictionaryLine>? ReadOnly { get; set; }
}

file sealed class DictionaryShapesValidator : Validator<DictionaryShapesModel> {
    protected override void Configure(ValidatorRuleBuilder<DictionaryShapesModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);
        var child = new DictionaryLineValidator();

        builder.RuleFor(static x => x.Concrete, nameof(DictionaryShapesModel.Concrete)).ForEach(child);
        builder.RuleFor(static x => x.Mutable, nameof(DictionaryShapesModel.Mutable)).ForEach(child);
        builder.RuleFor(static x => x.ReadOnly, nameof(DictionaryShapesModel.ReadOnly)).ForEach(child);
    }
}

internal sealed class DictionaryShelf {
    public Dictionary<string, DictionaryLine>? Lines { get; set; }
}

file sealed class DictionaryShelfValidator : Validator<DictionaryShelf> {
    protected override void Configure(ValidatorRuleBuilder<DictionaryShelf> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Lines, nameof(DictionaryShelf.Lines)).ForEach(new DictionaryLineValidator());
    }
}

internal sealed class NestedDictionaryModel {
    public Dictionary<string, DictionaryShelf>? Shelves { get; set; }
}

file sealed class NestedDictionaryValidator : Validator<NestedDictionaryModel> {
    protected override void Configure(ValidatorRuleBuilder<NestedDictionaryModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Shelves, nameof(NestedDictionaryModel.Shelves)).ForEach(new DictionaryShelfValidator());
    }
}

internal sealed class FilteredDictionaryModel {
    public Dictionary<string, DictionaryLine>? Items { get; set; }
}

file sealed class FilteredDictionaryValidator : Validator<FilteredDictionaryModel> {
    protected override void Configure(ValidatorRuleBuilder<FilteredDictionaryModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Items, nameof(FilteredDictionaryModel.Items))
               .ForEach(new DictionaryLineValidator())
               .Where(static line => !line.Ignore);
    }
}

file sealed class AsyncFilteredDictionaryValidator : Validator<FilteredDictionaryModel> {
    protected override void Configure(ValidatorRuleBuilder<FilteredDictionaryModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Items, nameof(FilteredDictionaryModel.Items))
               .ForEach(new DictionaryLineValidator())
               .WhereAsync(static (line, cancellationToken) => {
                   cancellationToken.ThrowIfCancellationRequested();
                   return ValueTask.FromResult(!line.Ignore);
               });
    }
}

[TestClass]
public sealed class DictionaryCollectionTests {
    [TestMethod]
    public void ForEach_ValidatesEveryDictionaryShapeWithKeyPaths() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["concrete"] = new DictionaryLine { Name = "" }
            },
            Mutable = new Dictionary<string, DictionaryLine> {
                ["mutable"] = new DictionaryLine { Name = "" }
            },
            ReadOnly = new Dictionary<string, DictionaryLine> {
                ["readonly"] = new DictionaryLine { Name = "" }
            }
        };

        var result = new DictionaryShapesValidator().TestValidate(model);

        result.ShouldHaveValidationErrors()
              .WithErrorCount(3)
              .ForMember("Concrete[\"concrete\"].Name")
              .WithCount(1);
        result.ShouldHaveValidationErrorFor("Mutable[\"mutable\"].Name");
        result.ShouldHaveValidationErrorFor("ReadOnly[\"readonly\"].Name");
    }

    [TestMethod]
    public void ForEach_NullAndEmptyDictionaries_AreSkipped() {
        var nullModel = new DictionaryShapesModel {
            Concrete = null,
            Mutable = null,
            ReadOnly = null
        };

        new DictionaryShapesValidator().TestValidate(nullModel).ShouldNotHaveValidationErrors();

        var emptyModel = new DictionaryShapesModel {
            Concrete = [],
            Mutable = new Dictionary<string, DictionaryLine>(),
            ReadOnly = new Dictionary<string, DictionaryLine>()
        };

        new DictionaryShapesValidator().TestValidate(emptyModel).ShouldNotHaveValidationErrors();
    }

    [TestMethod]
    public void ForEach_NullValues_AreSkipped() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["missing"] = null!
            }
        };

        new DictionaryShapesValidator().TestValidate(model).ShouldNotHaveValidationErrors();
    }

    [TestMethod]
    public void ForEach_NestedDictionaries_BuildDeepKeyPaths() {
        var model = new NestedDictionaryModel {
            Shelves = new Dictionary<string, DictionaryShelf> {
                ["s1"] = new DictionaryShelf {
                    Lines = new Dictionary<string, DictionaryLine> {
                        ["l1"] = new DictionaryLine { Name = "" }
                    }
                }
            }
        };

        new NestedDictionaryValidator()
            .TestValidate(model)
            .ShouldHaveValidationErrorFor("Shelves[\"s1\"].Lines[\"l1\"].Name")
            .WithCount(1);
    }

    [TestMethod]
    public void Where_FiltersValuesAndPreservesKeys() {
        var model = new FilteredDictionaryModel {
            Items = new Dictionary<string, DictionaryLine> {
                ["skip"] = new DictionaryLine { Name = "", Ignore = true },
                ["keep"] = new DictionaryLine { Name = "", Ignore = false }
            }
        };

        var result = new FilteredDictionaryValidator().TestValidate(model);

        result.ShouldHaveValidationErrors()
              .WithErrorCount(1)
              .ForMember("Items[\"keep\"].Name")
              .WithCount(1);
        result.ShouldNotHaveValidationErrorFor("Items[\"skip\"].Name");
    }

    [TestMethod]
    public async Task WhereAsync_FiltersValuesOnTheAsyncPathAsync() {
        var model = new FilteredDictionaryModel {
            Items = new Dictionary<string, DictionaryLine> {
                ["skip"] = new DictionaryLine { Name = "", Ignore = true },
                ["keep"] = new DictionaryLine { Name = "", Ignore = false }
            }
        };

        var result = await new AsyncFilteredDictionaryValidator().TestValidateAsync(model, TestCancellation);

        result.ShouldHaveValidationErrorFor("Items[\"keep\"].Name").WithCount(1);
        result.ShouldNotHaveValidationErrorFor("Items[\"skip\"].Name");
    }

    [TestMethod]
    public void ForEach_EscapesQuotesAndBackslashesInKeys() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["a\"b\\c"] = new DictionaryLine { Name = "" }
            }
        };

        new DictionaryShapesValidator()
            .TestValidate(model)
            .ShouldHaveValidationErrorFor("Concrete[\"a\\\"b\\\\c\"].Name");
    }

    [TestMethod]
    public void IncludeProperties_SelectsASpecificDictionaryKey() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["a"] = new DictionaryLine { Name = "" },
                ["b"] = new DictionaryLine { Name = "" }
            }
        };

        var result = new DictionaryShapesValidator().Validate(
            model,
            new ValidationCallOptions { IncludeProperties = ["Concrete[\"a\"].Name"] });

        ValidationAssert.ErrorCount(result, 1);
        ValidationAssert.HasError(result, "Concrete[\"a\"].Name");
        ValidationAssert.NoErrorFor(result, "Concrete[\"b\"].Name");
    }

    [TestMethod]
    public void ExcludeProperties_LeavesTheOtherDictionaryKeysIntact() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["a"] = new DictionaryLine { Name = "" },
                ["b"] = new DictionaryLine { Name = "" }
            }
        };

        var result = new DictionaryShapesValidator().Validate(
            model,
            new ValidationCallOptions { ExcludeProperties = ["Concrete[\"a\"].Name"] });

        ValidationAssert.ErrorCount(result, 1);
        ValidationAssert.NoErrorFor(result, "Concrete[\"a\"].Name");
        ValidationAssert.HasError(result, "Concrete[\"b\"].Name");
    }

    [TestMethod]
    public void IncludeProperties_StillTreatsAKeyWildcardAsEveryKey() {
        var model = new DictionaryShapesModel {
            Concrete = new Dictionary<string, DictionaryLine> {
                ["a"] = new DictionaryLine { Name = "" },
                ["b"] = new DictionaryLine { Name = "" }
            }
        };

        var result = new DictionaryShapesValidator().Validate(
            model,
            new ValidationCallOptions { IncludeProperties = ["Concrete[*].Name"] });

        ValidationAssert.ErrorCount(result, 2);
        ValidationAssert.HasError(result, "Concrete[\"a\"].Name");
        ValidationAssert.HasError(result, "Concrete[\"b\"].Name");
    }

    private CancellationToken TestCancellation => TestContext?.CancellationToken ?? CancellationToken.None;

    public TestContext TestContext { get; set; } = null!;
}
