//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.Authentication.Serialization;

/// <summary>
/// Resolves a JSON message provider through the culture fallback chain
/// (<c>ar-SY</c> → <c>ar</c> → parent cultures → invariant).
/// </summary>
/// <param name="providers">The available providers keyed by culture name.</param>
internal sealed class CultureAwareJsonWrapper(IReadOnlyDictionary<string, JsonMessageProvider> providers)
    : IInnerMessageProvider {
    public async ValueTask<string?> GetMessageTemplateAsync(string key, CultureInfo culture, CancellationToken cancellationToken = default) {
        var current = culture;
        while(current is not null) {
            if(providers.TryGetValue(current.Name, out var provider) ||
                providers.TryGetValue(current.TwoLetterISOLanguageName, out provider)) {
                var result = await provider.GetMessageTemplateAsync(key, culture, cancellationToken).ConfigureAwait(false);
                if(result is not null) {
                    return result;
                }
            }

            if(current == CultureInfo.InvariantCulture) {
                break;
            }

            current = current.Parent;
        }

        return null;
    }
}
