# Jeninnet.Validation.Sample.AotModels

A small class library that declares a `[Validate]` model for the AOT smoke harness. It exists so
the generated validator is produced in a referenced assembly — the same shape a real application
with a shared models library has — rather than inside the executable itself.

## Used by

- `Jeninnet.Validation.AotSmoke` — publishes a NativeAOT executable that runs the generated
  validators and fails if any step throws.
