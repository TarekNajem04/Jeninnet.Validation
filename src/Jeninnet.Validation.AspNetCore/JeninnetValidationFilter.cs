//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AspNetCore;

/// <summary>
/// Validates MVC action arguments with the registered <see cref="IValidator{T}"/> and feeds
/// <see cref="Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary"/>.
/// </summary>
/// <param name="options">The MVC validation options.</param>
/// <param name="interceptors">Optional validation interceptors, run in registration order.</param>
public sealed class JeninnetValidationFilter(
    MvcValidationOptions options,
    IEnumerable<IValidationInterceptor> interceptors) : IAsyncActionFilter {
    private static readonly ConcurrentDictionary<Type, Type> _validatorInterfaces = new();
    private readonly IReadOnlyList<IValidationInterceptor>? _interceptors =
        interceptors is null ? null : [.. interceptors];

    /// <summary>
    /// Initializes a new instance of the <see cref="JeninnetValidationFilter"/> class without
    /// interceptors.
    /// </summary>
    /// <param name="options">The MVC validation options.</param>
    public JeninnetValidationFilter(MvcValidationOptions options)
        : this(options, []) {
    }

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next) {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if(ShouldSkip(context.ActionDescriptor)) {
            await next().ConfigureAwait(false);
            return;
        }

        var ruleSets = GetRuleSets(context.ActionDescriptor);
        var requestServices = context.HttpContext.RequestServices;
        var hasErrors = false;
        var started = Stopwatch.GetTimestamp();
        string? validatedModelType = null;
        var skippedArguments = GetSkippedArgumentNames(context.ActionDescriptor);

        foreach(var argument in context.ActionArguments) {
            if(argument.Value is null || skippedArguments?.Contains(argument.Key) == true) {
                continue;
            }

            var (argumentHasErrors, argumentModelType) = await ValidateArgumentAsync(
                argument, context, ruleSets, requestServices).ConfigureAwait(false);
            hasErrors |= argumentHasErrors;
            validatedModelType ??= argumentModelType;
        }

        if(hasErrors) {
            SetProblemResult(context, validatedModelType, started);
            return;
        }

        await next().ConfigureAwait(false);
    }

    private async ValueTask<(bool HasErrors, string? ValidatedModelType)> ValidateArgumentAsync(
        KeyValuePair<string, object?> argument,
        ActionExecutingContext context,
        IEnumerable<string>? ruleSets,
        IServiceProvider requestServices) {
        var hasErrors = false;

        if(argument.Value is IFormFile formFile) {
            if(options.FileOptions.ValidateFormFiles) {
                hasErrors = await ValidateFileAsync(
                    formFile,
                    typeof(IFormFile),
                    argument.Key,
                    context,
                    ruleSets,
                    requestServices).ConfigureAwait(false);
            }

            return (hasErrors, null);
        }

        if(argument.Value is IFormFileCollection files) {
            if(options.FileOptions.ValidateFileCollections) {
                hasErrors = await ValidateFileCollectionAsync(
                    files,
                    argument.Key,
                    context,
                    ruleSets,
                    requestServices).ConfigureAwait(false);
            }

            return (hasErrors, null);
        }

        return await ValidateModelAsync(argument.Value!, context, ruleSets, requestServices).ConfigureAwait(false);
    }

    private async ValueTask<(bool HasErrors, string? ValidatedModelType)> ValidateModelAsync(
        object model,
        ActionExecutingContext context,
        IEnumerable<string>? ruleSets,
        IServiceProvider requestServices) {
        var modelType = model.GetType();
        var validatorInterface = _validatorInterfaces.GetOrAdd(
            modelType, static type => typeof(IValidator<>).MakeGenericType(type));
        var validator = requestServices.GetService(validatorInterface)
            ?? ValidationConfiguration.CreateValidator(modelType, requestServices);

        if(validator is null) {
            return (false, null);
        }

        var validatedModelType = modelType.FullName ?? modelType.Name;
        var result = await InvokeValidatorAsync(validator, model, ruleSets, requestServices, context).ConfigureAwait(false);

        if(result.IsValid) {
            return (false, validatedModelType);
        }

        await AddModelErrorsAsync(result, context).ConfigureAwait(false);
        return (true, validatedModelType);
    }

    private async ValueTask<ValidationResult> InvokeValidatorAsync(
        object validator,
        object model,
        IEnumerable<string>? ruleSets,
        IServiceProvider requestServices,
        ActionExecutingContext context) {
        var modelType = model.GetType();
        var invoker = ValidationInvoker.Invokers.GetOrAdd(modelType, static type => ValidationInvoker.Create(type));

        if(_interceptors is null || _interceptors.Count is 0) {
            return await invoker(validator, model, ruleSets, requestServices, context.HttpContext.RequestAborted)
                .ConfigureAwait(false);
        }

        var interceptorContext = new ValidationInterceptorContext(
            model,
            modelType,
            validator.GetType().FullName,
            requestServices,
            context.HttpContext,
            context.HttpContext.GetEndpoint(),
            context.ActionDescriptor);

        return await ValidationInterceptorInvoker.InvokeAsync(
            _interceptors,
            interceptorContext,
            cancellationToken => invoker(validator, model, ruleSets, requestServices, cancellationToken),
            context.HttpContext.RequestAborted).ConfigureAwait(false);
    }

    private async ValueTask AddModelErrorsAsync(ValidationResult result, ActionExecutingContext context) {
        var localizer = context.HttpContext.RequestServices.GetService<IMessageLocalizer>();

        foreach(var error in result.Errors) {
            var key = options.ModelStateKeySelector?.Invoke(error) ?? error.MemberName;
            context.ModelState.AddModelError(
                key,
                await FormatAsync(error, localizer, context.HttpContext.RequestAborted).ConfigureAwait(false));
        }
    }

    private void SetProblemResult(ActionExecutingContext context, string? validatedModelType, long started) {
        var elapsed = Stopwatch.GetElapsedTime(started);
        var problem = new ValidationProblemDetails(context.ModelState);
        ValidationProblemExtensions.EnrichProblem(
            problem,
            context.HttpContext,
            options.ProblemOptions,
            validatedModelType,
            elapsed);

        context.Result = new BadRequestObjectResult(problem);
    }

    private async ValueTask<bool> ValidateFileAsync(
        object file,
        Type validatorType,
        string keyPrefix,
        ActionExecutingContext context,
        IEnumerable<string>? ruleSets,
        IServiceProvider requestServices) {
        var validator = ResolveFileValidator(validatorType, requestServices);

        if(validator is null) {
            return false;
        }

        var invoker = ValidationInvoker.Invokers.GetOrAdd(
            validatorType, static type => ValidationInvoker.Create(type));
        var cancellationToken = context.HttpContext.RequestAborted;
        var result = _interceptors is null || _interceptors.Count is 0
            ? await invoker(validator, file, ruleSets, requestServices, cancellationToken).ConfigureAwait(false)
            : await ValidationInterceptorInvoker.InvokeAsync(
                _interceptors,
                new ValidationInterceptorContext(
                    file,
                    validatorType,
                    validator.GetType().FullName,
                    requestServices,
                    context.HttpContext,
                    context.HttpContext.GetEndpoint(),
                    context.ActionDescriptor),
                token => invoker(validator, file, ruleSets, requestServices, token),
                cancellationToken).ConfigureAwait(false);

        if(result.IsValid) {
            return false;
        }

        var localizer = requestServices.GetService<IMessageLocalizer>();

        foreach(var error in result.Errors) {
            var key = options.ModelStateKeySelector?.Invoke(error) ??
                      (string.IsNullOrEmpty(error.MemberName) || error.MemberName is "Value"
                          ? keyPrefix
                          : $"{keyPrefix}.{error.MemberName}");

            context.ModelState.AddModelError(
                key,
                await FormatAsync(error, localizer, cancellationToken).ConfigureAwait(false));
        }

        return true;
    }

    private async ValueTask<bool> ValidateFileCollectionAsync(
        IFormFileCollection files,
        string keyPrefix,
        ActionExecutingContext context,
        IEnumerable<string>? ruleSets,
        IServiceProvider requestServices) {
        var collectionValidator = ResolveFileValidator(typeof(IFormFileCollection), requestServices);

        if(collectionValidator is not null) {
            return await ValidateFileAsync(
                files,
                typeof(IFormFileCollection),
                keyPrefix,
                context,
                ruleSets,
                requestServices).ConfigureAwait(false);
        }

        var hasErrors = false;

        for(var index = 0; index < files.Count; index++) {
            hasErrors |= await ValidateFileAsync(
                files[index],
                typeof(IFormFile),
                $"{keyPrefix}[{index}]",
                context,
                ruleSets,
                requestServices).ConfigureAwait(false);
        }

        return hasErrors;
    }

    private static object? ResolveFileValidator(Type fileType, IServiceProvider requestServices) {
        var validatorInterface = _validatorInterfaces.GetOrAdd(
            fileType, static type => typeof(IValidator<>).MakeGenericType(type));

        return requestServices.GetService(validatorInterface);
    }

    private static HashSet<string>? GetSkippedArgumentNames(ActionDescriptor descriptor) {
        if(descriptor is not ControllerActionDescriptor controller) {
            return null;
        }

        HashSet<string>? names = null;

        foreach(var parameter in controller.Parameters) {
            if(parameter is ControllerParameterDescriptor { ParameterInfo: { } parameterInfo } &&
               parameterInfo.GetCustomAttribute<SkipValidationAttribute>(inherit: true) is not null) {
                (names ??= [with(StringComparer.Ordinal)]).Add(parameter.Name);
            }
        }

        return names;
    }

    private static bool ShouldSkip(ActionDescriptor descriptor) {
        if(descriptor.EndpointMetadata.OfType<SkipJeninnetValidationAttribute>().Any()) {
            return true;
        }

        if(descriptor is not ControllerActionDescriptor controller) {
            return false;
        }

        return controller.MethodInfo?.GetCustomAttribute<SkipJeninnetValidationAttribute>(inherit: true) is not null ||
               controller.ControllerTypeInfo?.GetCustomAttribute<SkipJeninnetValidationAttribute>(inherit: true) is not null;
    }

    private static IEnumerable<string>? GetRuleSets(ActionDescriptor descriptor) {
        var metadata = descriptor.EndpointMetadata.OfType<JeninnetValidationRuleSetsAttribute>().FirstOrDefault();

        if(metadata is not null) {
            return metadata.RuleSets;
        }

        if(descriptor is not ControllerActionDescriptor controller) {
            return null;
        }

        var method = controller.MethodInfo.GetCustomAttribute<JeninnetValidationRuleSetsAttribute>(inherit: true);
        if(method is not null) {
            return method.RuleSets;
        }

        return controller.ControllerTypeInfo
            .GetCustomAttribute<JeninnetValidationRuleSetsAttribute>(inherit: true)?
            .RuleSets;
    }

    private async ValueTask<string> FormatAsync(
        ValidationError error,
        IMessageLocalizer? localizer,
        CancellationToken cancellationToken) {
        var message = error.Message;

        if(message is null &&
           !error.MessageIsAuthored &&
           localizer is not null &&
           error.MessageKey is not null) {
            var parameters = ValidationProblemExtensions.ToLocalizationParameters(error.MessageParameters);

            message = await localizer
                .LocalizeAsync(error.MessageKey, parameters, CultureInfo.CurrentUICulture, cancellationToken)
                .ConfigureAwait(false);
        }

        message ??= error.MessageKey ?? error.ErrorCode ?? "Invalid";

        if(options.IncludeErrorCodes && error.ErrorCode is not null &&
           !string.Equals(error.ErrorCode, message, StringComparison.Ordinal)) {
            message = $"{message} [{error.ErrorCode}]";
        }

        if(options.IncludeSeverities) {
            message = $"{message} ({error.Severity})";
        }

        return message;
    }
}
