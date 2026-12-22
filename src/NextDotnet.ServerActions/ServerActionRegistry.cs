using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace NextDotnet.ServerActions;

internal enum ParameterSource
{
    /// <summary>A JSON argument sent by the caller.</summary>
    Argument,
    /// <summary>A FormData argument sent by the caller.</summary>
    Form,
    /// <summary>Provided by the server: a service, the context, the cancellation token.</summary>
    Server,
}

internal sealed record ServerActionParameter(ParameterInfo Info, ParameterSource Source)
{
    public string Name => Info.Name!;
    public Type Type => Info.ParameterType;
}

internal sealed class ServerActionDescriptor
{
    public required string Id { get; init; }
    public required string Group { get; init; }
    public required string FunctionName { get; init; }
    public required MethodInfo Method { get; init; }
    public required IReadOnlyList<ServerActionParameter> Parameters { get; init; }
    /// <summary>The awaited return type; <c>typeof(void)</c> when there is none.</summary>
    public required Type ResultType { get; init; }
    public required IReadOnlyList<IAuthorizeData> AuthorizeData { get; init; }

    public bool ReturnsActionState =>
        ResultType.IsGenericType && ResultType.GetGenericTypeDefinition() == typeof(ActionState<>);

    public IEnumerable<ServerActionParameter> ClientParameters =>
        Parameters.Where(p => p.Source != ParameterSource.Server);
}

internal sealed class ServerActionRegistry
{
    private readonly Dictionary<string, ServerActionDescriptor> _actions = new(StringComparer.Ordinal);

    public ServerActionRegistry(IOptions<ServerActionsOptions> options, IServiceProviderIsService isService)
    {
        var assemblies = options.Value.Assemblies.Count > 0
            ? options.Value.Assemblies
            : Assembly.GetEntryAssembly() is { } entry ? [entry] : [];

        foreach (var type in assemblies.Distinct().SelectMany(a => a.GetTypes()))
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var method in type.GetMethods(flags))
            {
                if (method.GetCustomAttribute<ServerActionAttribute>() is not { } attribute)
                {
                    continue;
                }

                var action = Describe(type, method, attribute, isService);
                if (!_actions.TryAdd(action.Id, action))
                {
                    throw new InvalidOperationException(
                        $"Two server actions have the id '{action.Id}': {Format(_actions[action.Id].Method)} and {Format(method)}. " +
                        "Rename one, or set ServerActionAttribute.Name.");
                }
            }
        }
    }

    public IReadOnlyCollection<ServerActionDescriptor> Actions => _actions.Values;

    public ServerActionDescriptor? Find(string id) => _actions.GetValueOrDefault(id);

    private static string Format(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";

    private static ServerActionDescriptor Describe(
        Type type, MethodInfo method, ServerActionAttribute attribute, IServiceProviderIsService isService)
    {
        if (type.IsGenericTypeDefinition || method.IsGenericMethodDefinition)
        {
            throw new InvalidOperationException($"The server action {Format(method)} cannot be generic.");
        }

        if (!method.IsStatic && type.IsAbstract)
        {
            throw new InvalidOperationException($"The server action {Format(method)} is an instance method of an abstract class.");
        }

        var group = type.GetCustomAttribute<ServerActionGroupAttribute>()?.Name ?? Naming.Kebab(TrimSuffix(type.Name, "Actions"));
        var name = attribute.Name ?? Naming.Camel(TrimSuffix(method.Name, "Async"));

        var parameters = method.GetParameters().Select(p => new ServerActionParameter(p, Classify(p, isService))).ToList();
        if (parameters.Any(p => p.Info.ParameterType.IsByRef))
        {
            throw new InvalidOperationException($"The server action {Format(method)} has a ref or out parameter.");
        }

        var authorize = type.GetCustomAttributes(inherit: true).Concat(method.GetCustomAttributes(inherit: true)).ToList();

        return new ServerActionDescriptor
        {
            Id = $"{group}/{name}",
            Group = group,
            FunctionName = name,
            Method = method,
            Parameters = parameters,
            ResultType = UnwrapTask(method.ReturnType),
            AuthorizeData = method.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any()
                ? []
                : authorize.OfType<IAuthorizeData>().ToList(),
        };
    }

    private static ParameterSource Classify(ParameterInfo parameter, IServiceProviderIsService isService)
    {
        var type = parameter.ParameterType;
        if (parameter.GetCustomAttribute<FormDataAttribute>() is not null || type == typeof(ActionFormData))
        {
            return ParameterSource.Form;
        }

        if (type == typeof(ServerActionContext) || type == typeof(HttpContext) || type == typeof(CancellationToken)
            || parameter.GetCustomAttribute<FromServicesAttribute>() is not null
            || parameter.GetCustomAttribute<FromKeyedServicesAttribute>() is not null
            || isService.IsService(type))
        {
            return ParameterSource.Server;
        }

        return ParameterSource.Argument;
    }

    internal static Type UnwrapTask(Type type)
    {
        if (type == typeof(Task) || type == typeof(ValueTask))
        {
            return typeof(void);
        }

        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(Task<>) || type.GetGenericTypeDefinition() == typeof(ValueTask<>)))
        {
            return type.GetGenericArguments()[0];
        }

        return type;
    }

    private static string TrimSuffix(string value, string suffix) =>
        value.Length > suffix.Length && value.EndsWith(suffix, StringComparison.Ordinal) ? value[..^suffix.Length] : value;
}

internal static class Naming
{
    public static string Camel(string value) =>
        value.Length == 0 || char.IsLower(value[0]) ? value : System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(value);

    public static string Kebab(string value)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsUpper(c) && i > 0 && (char.IsLower(value[i - 1]) || (i + 1 < value.Length && char.IsLower(value[i + 1]))))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }
}
