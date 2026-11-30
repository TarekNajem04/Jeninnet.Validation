# Jeninnet Validation Rule Pack

A reusable rule pack generated from the `jeninnet-rulepack` template.

Replace the sample model, attribute, factory, fluent validator, message key, and culture resources
with your own rules. Keep the following contract:

- generated validators come from `[Validate]` models and the source generator;
- pack-owned message keys stay dot-delimited and namespaced;
- `Resources/*.json` includes every key for every shipped culture;
- public API baselines are committed and enforced;
- the pack targets `net10.0` and declares no product `<Version>`.
