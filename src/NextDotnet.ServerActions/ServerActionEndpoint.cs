using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace NextDotnet.ServerActions;

/// <summary>Runs an action for a request of the Next.js server and writes the response.</summary>
internal sealed class ServerActionEndpoint(
    ServerActionRegistry registry,
    IOptions<ServerActionsOptions> options,
    IHostEnvironment environment,
    ILogger<ServerActionEndpoint> logger)
{
    public const string SecretHeader = "x-server-actions-secret";

    private readonly ServerActionsOptions _options = options.Value;

    private sealed record Error(string Code, string Message, int Status, IReadOnlyDictionary<string, string[]>? FieldErrors = null);

    public async Task HandleAsync(HttpContext http, string id)
    {
        var context = new ServerActionContext(http);
        http.RequestServices.GetRequiredService<ServerActionContextHolder>().Context = context;
        var action = registry.Find(id);
        object? result = null;
        Error? error;

        try
        {
            error = CheckSecret(http);
            if (error is null && action is null)
            {
                error = new(ServerActionErrorCodes.ActionNotFound, $"There is no server action '{id}'.", StatusCodes.Status404NotFound);
            }

            error ??= await AuthorizeAsync(http, action!);
            if (error is null)
            {
                var arguments = await ReadArgumentsAsync(http, action!, context);
                error = Validate(action!, arguments);
                if (error is null)
                {
                    result = await InvokeAsync(http, action!, arguments);
                }
            }
        }
        catch (ServerActionRedirectException)
        {
            error = null;
        }
        catch (ServerActionException e)
        {
            error = new(e.Code, e.Message, e.StatusCode, e.FieldErrors);
        }
        catch (Exception e) when (e is JsonException or BadHttpRequestException or InvalidDataException)
        {
            error = new(ServerActionErrorCodes.InvalidArguments, $"The arguments of '{id}' are not valid: {e.Message}", StatusCodes.Status400BadRequest);
        }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
        {
            return;
        }
        catch (Exception e)
        {
            logger.LogError(e, "The server action {ActionId} failed.", id);
            var message = environment.IsDevelopment() ? $"{e.GetType().Name}: {e.Message}" : "The action failed.";
            error = new(ServerActionErrorCodes.InternalError, message, StatusCodes.Status500InternalServerError);
        }

        // An action that returns ActionState<T> gets its expected failures as a state, which is
        // what a form rendered with useActionState needs. Unexpected ones are still errors.
        if (error is not null && action is { ReturnsActionState: true }
            && error.Status is not (StatusCodes.Status500InternalServerError or StatusCodes.Status404NotFound)
            && error.Code != ServerActionErrorCodes.InvalidSecret)
        {
            result = FailedState(action.ResultType, error);
            error = null;
        }

        http.Response.StatusCode = error?.Status ?? StatusCodes.Status200OK;
        http.Response.ContentType = "application/json; charset=utf-8";
        http.Response.Headers.CacheControl = "no-store";

        await using var writer = new Utf8JsonWriter(http.Response.BodyWriter);
        writer.WriteStartObject();
        if (error is null)
        {
            writer.WritePropertyName("result");
            if (result is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                JsonSerializer.Serialize(writer, result, result.GetType(), _options.JsonSerializerOptions);
            }
        }
        else
        {
            writer.WritePropertyName("error");
            JsonSerializer.Serialize(writer, new { error.Code, error.Message, error.FieldErrors }, _options.JsonSerializerOptions);
        }

        writer.WritePropertyName("effects");
        JsonSerializer.Serialize(writer, context.Effects, _options.JsonSerializerOptions);
        writer.WriteEndObject();
        await writer.FlushAsync(http.RequestAborted);
    }

    private Error? CheckSecret(HttpContext http)
    {
        var expected = _options.SharedSecret;
        if (string.IsNullOrEmpty(expected))
        {
            return environment.IsDevelopment() || _options.AllowCallsWithoutSecret
                ? null
                : new(ServerActionErrorCodes.InvalidSecret,
                    "The backend has no ServerActionsOptions.SharedSecret, which is required outside Development.",
                    StatusCodes.Status500InternalServerError);
        }

        var actual = http.Request.Headers[SecretHeader].ToString();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes(expected))
            ? null
            : new(ServerActionErrorCodes.InvalidSecret, "The shared secret is missing or wrong.", StatusCodes.Status401Unauthorized);
    }

    private static async Task<Error?> AuthorizeAsync(HttpContext http, ServerActionDescriptor action)
    {
        if (action.AuthorizeData.Count == 0)
        {
            return null;
        }

        var policyProvider = http.RequestServices.GetService<IAuthorizationPolicyProvider>();
        var evaluator = http.RequestServices.GetService<IPolicyEvaluator>();
        if (policyProvider is null || evaluator is null)
        {
            throw new InvalidOperationException(
                $"The server action '{action.Id}' has [Authorize], which needs builder.Services.AddAuthorization().");
        }

        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, action.AuthorizeData);
        var authentication = await evaluator.AuthenticateAsync(policy!, http);
        if (authentication.Succeeded && authentication.Principal is not null)
        {
            http.User = authentication.Principal;
        }

        var authorization = await evaluator.AuthorizeAsync(policy!, authentication, http, resource: null);
        if (authorization.Succeeded)
        {
            return null;
        }

        return authorization.Forbidden
            ? new(ServerActionErrorCodes.Forbidden, "You are not allowed to do this.", StatusCodes.Status403Forbidden)
            : new(ServerActionErrorCodes.Unauthorized, "You need to sign in.", StatusCodes.Status401Unauthorized);
    }

    private async Task<object?[]> ReadArgumentsAsync(HttpContext http, ServerActionDescriptor action, ServerActionContext context)
    {
        if (_options.MaxRequestBodySize is { } limit
            && http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
        {
            feature.MaxRequestBodySize = limit;
        }

        // The body is {"args": [...]}, as JSON or, when a form has files, as the "args" field of
        // a multipart body whose "file" parts are referenced by index.
        JsonElement args;
        IReadOnlyList<IFormFile> files = [];
        if (http.Request.HasFormContentType)
        {
            var form = await http.Request.ReadFormAsync(http.RequestAborted);
            files = [.. form.Files];
            using var document = JsonDocument.Parse(form["args"].ToString());
            args = document.RootElement.Clone();
        }
        else
        {
            using var document = await JsonDocument.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted);
            args = document.RootElement.TryGetProperty("args", out var value) ? value.Clone() : default;
        }

        if (args.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The body must be {\"args\": [...]}.");
        }

        var json = _options.JsonSerializerOptions;
        var values = new object?[action.Parameters.Count];
        var index = 0;
        for (var i = 0; i < values.Length; i++)
        {
            var parameter = action.Parameters[i];
            if (parameter.Source == ParameterSource.Server)
            {
                values[i] = ResolveServerValue(http, parameter, context);
                continue;
            }

            var element = index < args.GetArrayLength() ? args[index] : default;
            index++;

            if (element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            {
                values[i] = parameter.Info.HasDefaultValue ? parameter.Info.DefaultValue
                    : parameter.Type.IsValueType ? Activator.CreateInstance(parameter.Type) : null;
            }
            else if (parameter.Source == ParameterSource.Form)
            {
                values[i] = FormBinder.Bind(ReadForm(element, files), parameter.Type, json);
            }
            else
            {
                values[i] = element.Deserialize(parameter.Type, json);
            }
        }

        return values;
    }

    private static ActionFormData ReadForm(JsonElement element, IReadOnlyList<IFormFile> files)
    {
        // {"$form": [[name, "text"], [name, {"$file": 0}], ...]}
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("$form", out var entries)
            || entries.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("A FormData argument was expected.");
        }

        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var fileValues = new Dictionary<string, List<ActionFile>>(StringComparer.Ordinal);
        foreach (var entry in entries.EnumerateArray())
        {
            var name = entry[0].GetString()!;
            var value = entry[1];
            if (value.ValueKind == JsonValueKind.String)
            {
                Add(values, name, value.GetString()!);
            }
            else if (value.TryGetProperty("$file", out var fileIndex) && fileIndex.GetInt32() is var n && n >= 0 && n < files.Count)
            {
                Add(fileValues, name, new ActionFile(files[n]));
            }
            else
            {
                throw new JsonException($"The form field '{name}' is not valid.");
            }
        }

        return new ActionFormData(values, fileValues);

        static void Add<T>(Dictionary<string, List<T>> target, string name, T value)
        {
            if (!target.TryGetValue(name, out var list))
            {
                target[name] = list = [];
            }

            list.Add(value);
        }
    }

    private static object? ResolveServerValue(HttpContext http, ServerActionParameter parameter, ServerActionContext context)
    {
        var type = parameter.Type;
        if (type == typeof(ServerActionContext))
        {
            return context;
        }

        if (type == typeof(HttpContext))
        {
            return http;
        }

        if (type == typeof(CancellationToken))
        {
            return http.RequestAborted;
        }

        if (parameter.Info.GetCustomAttribute<FromKeyedServicesAttribute>() is { } keyed)
        {
            return ((IKeyedServiceProvider)http.RequestServices).GetRequiredKeyedService(type, keyed.Key);
        }

        return parameter.Info.HasDefaultValue
            ? http.RequestServices.GetService(type) ?? parameter.Info.DefaultValue
            : http.RequestServices.GetRequiredService(type);
    }

    private Error? Validate(ServerActionDescriptor action, object?[] arguments)
    {
        Dictionary<string, List<string>>? errors = null;
        for (var i = 0; i < arguments.Length; i++)
        {
            var parameter = action.Parameters[i];
            var value = arguments[i];
            if (parameter.Source == ParameterSource.Server || value is null or string or ActionFormData
                || value.GetType().IsPrimitive || value is System.Collections.IEnumerable)
            {
                continue;
            }

            var results = new List<ValidationResult>();
            if (Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true))
            {
                continue;
            }

            errors ??= new(StringComparer.Ordinal);
            foreach (var result in results)
            {
                var members = result.MemberNames.Any() ? result.MemberNames : [""];
                foreach (var member in members)
                {
                    var name = _options.JsonSerializerOptions.PropertyNamingPolicy?.ConvertName(member) ?? member;
                    if (!errors.TryGetValue(name, out var messages))
                    {
                        errors[name] = messages = [];
                    }

                    messages.Add(result.ErrorMessage ?? "The value is not valid.");
                }
            }
        }

        return errors is null
            ? null
            : new(ServerActionErrorCodes.ValidationFailed, "Check the highlighted fields.", StatusCodes.Status422UnprocessableEntity,
                errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }

    private static async Task<object?> InvokeAsync(HttpContext http, ServerActionDescriptor action, object?[] arguments)
    {
        var method = action.Method;
        var target = method.IsStatic ? null : ActivatorUtilities.GetServiceOrCreateInstance(http.RequestServices, method.DeclaringType!);

        object? returned;
        try
        {
            returned = method.Invoke(target, arguments);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }

        if (returned is null)
        {
            return null;
        }

        var type = method.ReturnType;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>))
        {
            returned = type.GetMethod(nameof(ValueTask<int>.AsTask))!.Invoke(returned, null)!;
        }
        else if (returned is ValueTask valueTask)
        {
            returned = valueTask.AsTask();
        }

        if (returned is Task task)
        {
            await task;
            return action.ResultType == typeof(void) ? null : task.GetType().GetProperty(nameof(Task<int>.Result))!.GetValue(task);
        }

        return returned;
    }

    private static object FailedState(Type stateType, Error error) =>
        typeof(ActionState).GetMethod(nameof(ActionState.Failure))!
            .MakeGenericMethod(stateType.GetGenericArguments()[0])
            .Invoke(null, [error.Message, error.Code, error.FieldErrors])!;
}
