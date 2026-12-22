using System.Text.Json;
using System.Text.Json.Serialization;

namespace NextDotnet.ServerActions;

/// <summary>A file sent in the <c>FormData</c> of a form submission.</summary>
[JsonConverter(typeof(ActionFileJsonConverter))]
public sealed class ActionFile
{
    private readonly IFormFile _file;

    internal ActionFile(IFormFile file) => _file = file;

    /// <summary>The file name given by the browser. Do not trust it as a path.</summary>
    public string FileName => _file.FileName;

    /// <summary>The content type given by the browser.</summary>
    public string ContentType => _file.ContentType;

    /// <summary>The size in bytes.</summary>
    public long Length => _file.Length;

    /// <summary>Opens the content for reading.</summary>
    public Stream OpenReadStream() => _file.OpenReadStream();

    /// <summary>Copies the content to a stream.</summary>
    public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default) =>
        _file.CopyToAsync(target, cancellationToken);
}

/// <summary>
/// The raw <c>FormData</c> of a form submission. Use it as a parameter type when binding to a
/// class is not enough.
/// </summary>
public sealed class ActionFormData
{
    private readonly Dictionary<string, List<string>> _values;
    private readonly Dictionary<string, List<ActionFile>> _files;

    internal ActionFormData(Dictionary<string, List<string>> values, Dictionary<string, List<ActionFile>> files)
    {
        _values = values;
        _files = files;
    }

    /// <summary>The names of the text fields.</summary>
    public IEnumerable<string> Keys => _values.Keys;

    /// <summary>The first value of a text field, or null.</summary>
    public string? Get(string name) => _values.TryGetValue(name, out var v) && v.Count > 0 ? v[0] : null;

    /// <summary>All the values of a text field.</summary>
    public IReadOnlyList<string> GetAll(string name) => _values.TryGetValue(name, out var v) ? v : [];

    /// <summary>The first file of a file field, or null.</summary>
    public ActionFile? GetFile(string name) => _files.TryGetValue(name, out var v) && v.Count > 0 ? v[0] : null;

    /// <summary>All the files of a file field.</summary>
    public IReadOnlyList<ActionFile> GetFiles(string name) => _files.TryGetValue(name, out var v) ? v : [];

    internal Dictionary<string, List<string>> Values => _values;
    internal Dictionary<string, List<ActionFile>> Files => _files;
}

internal sealed class ActionFileJsonConverter : JsonConverter<ActionFile>
{
    // Files travel next to the JSON, so the JSON holds an index into the files of the form
    // being bound. Binding is synchronous, which makes a thread-static slot enough.
    [ThreadStatic]
    internal static List<ActionFile>? Current;

    public override ActionFile? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && Current is { } files)
        {
            var index = reader.GetInt32();
            if (index >= 0 && index < files.Count)
            {
                return files[index];
            }
        }

        throw new JsonException("A file can only be sent in the FormData of a form.");
    }

    public override void Write(Utf8JsonWriter writer, ActionFile value, JsonSerializerOptions options) =>
        throw new NotSupportedException("A server action cannot return a file.");
}
