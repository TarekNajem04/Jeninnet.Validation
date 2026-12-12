//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.ClientRules.Forms;

/// <summary>
/// Options for the descriptor-driven form-schema projection.
/// </summary>
/// <remarks>
/// The projection is a UI hint layer. It never changes validation behavior and never claims that a
/// server-only rule can run in the browser; per-rule safety comes from the client-rules writer.
/// </remarks>
public sealed class FormSchemaOptions {
    /// <summary>
    /// Gets or sets the payload schema version stamped into the document. Defaults to <c>1.0</c>.
    /// </summary>
    public string SchemaVersion { get; set; } = "1.0";

    /// <summary>
    /// Gets the options forwarded to the embedded per-field client rules.
    /// </summary>
    public ClientRulesOptions ClientRules { get; } = new();

    /// <summary>
    /// Gets consumer-supplied presentation hints keyed by member path.
    /// </summary>
    /// <remarks>
    /// Paths use code-facing names and dot notation (<c>Address.City</c>). Collection members use
    /// <c>[]</c> for their elements (<c>Contacts[].Email</c>). Hints override inferred labels and
    /// input kinds; validation rules never invent read-only or visibility state.
    /// </remarks>
    public IDictionary<string, FormFieldHint> Hints { get; } =
        new Dictionary<string, FormFieldHint>(StringComparer.Ordinal);

    /// <summary>
    /// Gets or sets how many nested levels are projected. Defaults to <c>8</c>.
    /// </summary>
    /// <remarks>
    /// A deeper nested descriptor is not expanded; its field is marked server-only with the
    /// <c>nestedDepth</c> reason. Set <c>0</c> to project top-level fields only.
    /// </remarks>
    public int MaxDepth { get; set; } = 8;
}

/// <summary>
/// Optional presentation hints for one form field. Unset values stay <see langword="null"/> in the
/// payload so a consumer can apply its own defaults.
/// </summary>
public sealed class FormFieldHint {
    /// <summary>
    /// Gets or sets the label to display instead of the descriptor display name.
    /// </summary>
    public string? Label { get; set; }

    /// <summary>
    /// Gets or sets the input-kind hint, for example <c>text</c>, <c>email</c>, <c>number</c>, or
    /// <c>select</c>. The writer does not restrict custom values.
    /// </summary>
    public string? Input { get; set; }

    /// <summary>
    /// Gets or sets whether the consumer should render the field read-only.
    /// </summary>
    public bool? ReadOnly { get; set; }

    /// <summary>
    /// Gets or sets whether the consumer should render the field.
    /// </summary>
    public bool? Visible { get; set; }
}
