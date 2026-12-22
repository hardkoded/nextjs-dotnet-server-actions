using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace NextDotnet.ServerActions;

/// <summary>Binds the fields of a FormData, which are all strings, to a class.</summary>
internal static class FormBinder
{
    public static object? Bind(ActionFormData form, Type targetType, JsonSerializerOptions options)
    {
        if (targetType == typeof(ActionFormData))
        {
            return form;
        }

        // The fields are turned into the JSON the type would deserialize from, so that records,
        // constructors, required members and converters all work as they do for JSON arguments.
        var json = new JsonObject();
        var files = new List<ActionFile>();
        foreach (var property in GetProperties(targetType))
        {
            var jsonName = JsonName(property, options);
            var fieldName = form.Values.Keys.Concat(form.Files.Keys).FirstOrDefault(k =>
                string.Equals(k, property.Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(k, jsonName, StringComparison.OrdinalIgnoreCase));
            if (fieldName is null)
            {
                continue;
            }

            var node = Convert(property.PropertyType, form.GetAll(fieldName), form.GetFiles(fieldName), files);
            if (node is not null)
            {
                json[jsonName] = node;
            }
        }

        ActionFileJsonConverter.Current = files;
        try
        {
            return json.Deserialize(targetType, options);
        }
        finally
        {
            ActionFileJsonConverter.Current = null;
        }
    }

    internal static IEnumerable<PropertyInfo> GetProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0 && p.GetCustomAttribute<JsonIgnoreAttribute>() is null);

    internal static string JsonName(PropertyInfo property, JsonSerializerOptions options) =>
        property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
        ?? options.PropertyNamingPolicy?.ConvertName(property.Name)
        ?? property.Name;

    private static JsonNode? Convert(Type type, IReadOnlyList<string> values, IReadOnlyList<ActionFile> fileValues, List<ActionFile> files)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type == typeof(ActionFile))
        {
            return fileValues.Count > 0 ? AddFile(fileValues[0], files) : null;
        }

        if (ElementType(type) is { } elementType)
        {
            var array = new JsonArray();
            if (elementType == typeof(ActionFile))
            {
                foreach (var file in fileValues)
                {
                    array.Add(AddFile(file, files));
                }
            }
            else
            {
                foreach (var value in values)
                {
                    if (ConvertScalar(elementType, value) is { } item)
                    {
                        array.Add(item);
                    }
                }
            }

            return array;
        }

        return values.Count > 0 ? ConvertScalar(type, values[0]) : null;
    }

    private static JsonNode AddFile(ActionFile file, List<ActionFile> files)
    {
        files.Add(file);
        return JsonValue.Create(files.Count - 1);
    }

    private static JsonNode? ConvertScalar(Type type, string value)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type == typeof(string))
        {
            return JsonValue.Create(value);
        }

        if (type == typeof(bool))
        {
            // A checked checkbox without a value attribute is sent as "on".
            return JsonValue.Create(value is "on" or "true" or "True" or "1");
        }

        // An input left empty is sent as an empty string, which means "no value" for anything
        // but a string.
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (IsNumber(type))
        {
            return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                ? JsonValue.Create(number)
                : JsonValue.Create(value); // let the serializer report it
        }

        return JsonValue.Create(value);
    }

    private static Type? ElementType(Type type)
    {
        if (type == typeof(string) || type == typeof(byte[]))
        {
            return null;
        }

        if (type.IsArray)
        {
            return type.GetElementType();
        }

        if (!typeof(IEnumerable).IsAssignableFrom(type))
        {
            return null;
        }

        return type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            ?.GetGenericArguments()[0];
    }

    internal static bool IsNumber(Type type) => Type.GetTypeCode(type) is
        TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
        or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal
        && !type.IsEnum;
}
