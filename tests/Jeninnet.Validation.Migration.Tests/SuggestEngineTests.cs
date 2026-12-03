//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration.Tests;

/// <summary>
/// Covers deterministic suggestion inference in <see cref="SuggestEngine"/>.
/// </summary>
[TestClass]
public sealed class SuggestEngineTests {
    [TestMethod]
    public void Suggest_ArrayAndObject_EmitsReviewPlaceholders() {
        var directory = CreateWorkspace(("samples.json", """
            [
              { "items": [1, 2], "child": { "name": "x" } },
              { "items": [3], "child": { "name": "y" } }
            ]
            """));

        try {
            var report = SuggestEngine.Suggest(Path.Combine(directory, "samples.json"), "Order");

            MSTestAssertions.That(() => report.Suggestions.Should().Contain(s => s.Property == "items" && s.Rule == "NotNull()"));
            MSTestAssertions.That(() => report.Suggestions.Should().Contain(s => s.Property == "items" && s.Rule == "TODO:ForEach"));
            MSTestAssertions.That(() => report.Suggestions.Should().Contain(s => s.Property == "child" && s.Rule == "NotNull()"));
            MSTestAssertions.That(() => report.Suggestions.Should().Contain(s => s.Property == "child" && s.Rule == "TODO:SetValidator"));
            MSTestAssertions.That(() => report.ToCSharp().Should().Contain("// builder.RuleFor(static x => x.items, nameof(Order.items)).ForEach(/* review */);"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Suggest_NullableString_DoesNotSuggestNotEmpty() {
        var directory = CreateWorkspace(("samples.json", """
            [
              { "name": "Alice" },
              { "name": null }
            ]
            """));

        try {
            var report = SuggestEngine.Suggest(Path.Combine(directory, "samples.json"), "User");

            MSTestAssertions.That(() => report.Suggestions.Should().NotContain(s => s.Property == "name" && s.Rule == "NotEmpty()"));
            MSTestAssertions.That(() => report.Suggestions.Should().NotContain(s => s.Property == "name" && s.Rule == "NotNull()"));
            MSTestAssertions.That(() => report.Suggestions.Should().Contain(s => s.Property == "name" && s.Rule.StartsWith("MaximumLength(", StringComparison.Ordinal)));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Suggest_InvalidTypeName_FallsBackToModel() {
        var directory = CreateWorkspace(("samples.json", """{ "name": "Alice" }"""));

        try {
            var report = SuggestEngine.Suggest(Path.Combine(directory, "samples.json"), "not valid");

            MSTestAssertions.That(() => report.TypeName.Should().Be("Model"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateWorkspace(params (string Name, string Content)[] files) {
        var directory = Path.Combine(Path.GetTempPath(), "Jeninnet.Migration.Tests", Path.GetRandomFileName());
        Directory.CreateDirectory(directory);

        foreach(var (name, content) in files) {
            File.WriteAllText(Path.Combine(directory, name), content);
        }

        return directory;
    }
}
