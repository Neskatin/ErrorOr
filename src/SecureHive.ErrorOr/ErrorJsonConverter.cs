using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr;

/// <summary>
/// Reads and writes <see cref="Error"/> as a JSON object with <c>code</c>, <c>description</c>, <c>type</c>, and
/// <c>metadata</c> properties, and optionally its <see cref="Error.Origin"/>.
/// </summary>
/// <remarks>
/// <para>
/// The converter is applied automatically through <see cref="JsonConverterAttribute"/> on <see cref="Error"/> and works
/// the same with reflection-based and source-generated (<see cref="JsonSerializerContext"/>) serialization.
/// Property names follow <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>, and <see cref="ErrorType"/> is
/// written by name.
/// </para>
/// <para>
/// <see cref="Error.Origin"/> is excluded by default because it contains source file paths and member names. To keep it
/// for trusted internal serialization, such as caches or message queues, register a converter that includes it on the
/// options used for that purpose only. A converter in <see cref="JsonSerializerOptions.Converters"/> takes precedence
/// over the default one:
/// <code>internalOptions.Converters.Add(new ErrorJsonConverter { IncludeOrigin = true });</code>
/// Never use those options for responses sent to clients.
/// </para>
/// </remarks>
public sealed class ErrorJsonConverter : JsonConverter<Error>
{
    private const int CodeIndex = 0;
    private const int DescriptionIndex = 1;
    private const int TypeIndex = 2;
    private const int MetadataIndex = 3;
    private const int OriginIndex = 4;

    private const int FilePathIndex = 0;
    private const int LineNumberIndex = 1;
    private const int MemberNameIndex = 2;

    private static readonly string[] _errorTypeNames = Enum.GetNames<ErrorType>();
    private static readonly ErrorType[] _errorTypeValues = Enum.GetValues<ErrorType>();

    private PropertyNames? _names;

    /// <summary>
    /// Gets a value indicating whether <see cref="Error.Origin"/> is written and read.
    /// When <see langword="false"/> (the default), an <c>origin</c> property is treated as an unknown property.
    /// </summary>
    public bool IncludeOrigin { get; init; }

    /// <inheritdoc />
    public override Error Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Expected a JSON object for '{typeof(Error)}', but found '{reader.TokenType}'.");

        var names = GetNames(options);
        var candidates = IncludeOrigin ? names.Error : names.Error.AsSpan(0, OriginIndex);

        string? code = null;
        string? description = null;
        ErrorType type = default;
        IReadOnlyDictionary<string, object>? metadata = null;
        ErrorOrigin origin = default;
        var seen = 0;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var index = ReadPropertyIndex(ref reader, candidates, ref seen, typeof(Error), options);
            if (index < 0)
                continue;

            switch (index)
            {
                case CodeIndex:
                    code = ReadString(ref reader, names.Error[CodeIndex].Name);
                    break;
                case DescriptionIndex:
                    description = ReadString(ref reader, names.Error[DescriptionIndex].Name);
                    break;
                case TypeIndex:
                    type = ReadErrorType(ref reader);
                    break;
                case MetadataIndex:
                    metadata = ReadMetadata(ref reader, options);
                    break;
                default:
                    origin = ReadOrigin(ref reader, names, options);
                    break;
            }
        }

        return new(code ?? string.Empty, description ?? string.Empty, type, metadata, origin);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, Error value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        var names = GetNames(options);
        var ignoreNull = options.DefaultIgnoreCondition is JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault;

        writer.WriteStartObject();

        WriteString(writer, names.Error[CodeIndex].Encoded, value.Code, ignoreNull);
        WriteString(writer, names.Error[DescriptionIndex].Encoded, value.Description, ignoreNull);

        if (value.Type != default || options.DefaultIgnoreCondition != JsonIgnoreCondition.WhenWritingDefault)
        {
            if (Enum.GetName(value.Type) is { } typeName)
                writer.WriteString(names.Error[TypeIndex].Encoded, typeName);
            else
                writer.WriteNumber(names.Error[TypeIndex].Encoded, (int)value.Type);
        }

        if (value.Metadata is { } metadata)
        {
            writer.WritePropertyName(names.Error[MetadataIndex].Encoded);
            WriteMetadata(writer, metadata, options);
        }
        else if (!ignoreNull)
        {
            writer.WriteNull(names.Error[MetadataIndex].Encoded);
        }

        if (IncludeOrigin && value.Origin != default)
        {
            writer.WritePropertyName(names.Error[OriginIndex].Encoded);
            writer.WriteStartObject();
            WriteString(writer, names.Origin[FilePathIndex].Encoded, value.Origin.FilePath, ignoreNull);
            writer.WriteNumber(names.Origin[LineNumberIndex].Encoded, value.Origin.LineNumber);
            WriteString(writer, names.Origin[MemberNameIndex].Encoded, value.Origin.MemberName, ignoreNull);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    private PropertyNames GetNames(JsonSerializerOptions options)
    {
        // A converter instance is usually bound to one options instance; rebuild the names if it is reused elsewhere.
        var names = _names;
        if (names is null || !ReferenceEquals(names.Options, options))
            _names = names = new(options);

        return names;
    }

    /// <summary>
    /// Reads a property name, moves the reader to its value, and returns the index of the matching candidate.
    /// Unknown properties are skipped (or rejected when unmapped members are disallowed) and return -1.
    /// </summary>
    private static int ReadPropertyIndex(
        ref Utf8JsonReader reader,
        ReadOnlySpan<PropertyName> candidates,
        ref int seen,
        Type declaringType,
        JsonSerializerOptions options)
    {
        var index = MatchPropertyName(ref reader, candidates, options.PropertyNameCaseInsensitive);
        var propertyName = index < 0 ? reader.GetString() : null;

        reader.Read();

        if (index < 0)
        {
            if (options.UnmappedMemberHandling == JsonUnmappedMemberHandling.Disallow)
                throw new JsonException($"The JSON property '{propertyName}' could not be mapped to '{declaringType}'.");

            reader.Skip();
            return -1;
        }

        var flag = 1 << index;
        if ((seen & flag) != 0 && !options.AllowDuplicateProperties)
            throw new JsonException($"Duplicate JSON property '{candidates[index].Name}' for '{declaringType}'.");

        seen |= flag;
        return index;
    }

    private static int MatchPropertyName(ref Utf8JsonReader reader, ReadOnlySpan<PropertyName> candidates, bool caseInsensitive)
    {
        // Exact UTF-8 comparison first: allocation-free and the common case even with case-insensitive options.
        for (var i = 0; i < candidates.Length; i++)
            if (reader.ValueTextEquals(candidates[i].Utf8))
                return i;

        if (!caseInsensitive)
            return -1;

        var name = reader.GetString();

        for (var i = 0; i < candidates.Length; i++)
            if (string.Equals(name, candidates[i].Name, StringComparison.OrdinalIgnoreCase))
                return i;

        return -1;
    }

    private static string? ReadString(ref Utf8JsonReader reader, string propertyName) =>
        reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Null => null,
            _ => throw new JsonException($"Expected a string or null for '{propertyName}', but found '{reader.TokenType}'."),
        };

    private static ErrorType ReadErrorType(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number))
            return (ErrorType)number;

        if (reader.TokenType == JsonTokenType.String)
        {
            var name = reader.GetString();

            for (var i = 0; i < _errorTypeNames.Length; i++)
                if (string.Equals(name, _errorTypeNames[i], StringComparison.OrdinalIgnoreCase))
                    return _errorTypeValues[i];

            throw new JsonException($"The value '{name}' is not a valid '{typeof(ErrorType)}'.");
        }

        throw new JsonException($"Expected a string or number for '{typeof(ErrorType)}', but found '{reader.TokenType}'.");
    }

    private static Dictionary<string, object>? ReadMetadata(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Expected a JSON object or null for error metadata, but found '{reader.TokenType}'.");

        var metadata = new Dictionary<string, object>();
        var nodeOptions = new JsonNodeOptions { PropertyNameCaseInsensitive = options.PropertyNameCaseInsensitive };

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var key = reader.GetString()!;
            reader.Read();

            // Matches the built-in object handling: values become JsonElement (or JsonNode), and JSON null stays null.
            object? value = options.UnknownTypeHandling == JsonUnknownTypeHandling.JsonNode
                ? JsonNode.Parse(ref reader, nodeOptions)
                : reader.TokenType == JsonTokenType.Null ? null : JsonElement.ParseValue(ref reader);

            if (options.AllowDuplicateProperties)
                metadata[key] = value!;
            else if (!metadata.TryAdd(key, value!))
                throw new JsonException($"Duplicate error metadata key '{key}'.");
        }

        return metadata;
    }

    private static ErrorOrigin ReadOrigin(ref Utf8JsonReader reader, PropertyNames names, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return default;

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Expected a JSON object or null for '{typeof(ErrorOrigin)}', but found '{reader.TokenType}'.");

        string? filePath = null;
        var lineNumber = 0;
        string? memberName = null;
        var seen = 0;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var index = ReadPropertyIndex(ref reader, names.Origin, ref seen, typeof(ErrorOrigin), options);

            switch (index)
            {
                case FilePathIndex:
                    filePath = ReadString(ref reader, names.Origin[FilePathIndex].Name);
                    break;
                case LineNumberIndex:
                    if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out lineNumber))
                        throw new JsonException($"Expected an integer for '{names.Origin[LineNumberIndex].Name}', but found '{reader.TokenType}'.");
                    break;
                case MemberNameIndex:
                    memberName = ReadString(ref reader, names.Origin[MemberNameIndex].Name);
                    break;
            }
        }

        return new(filePath, lineNumber, memberName);
    }

    private static void WriteString(Utf8JsonWriter writer, JsonEncodedText name, string? value, bool ignoreNull)
    {
        if (value is not null)
            writer.WriteString(name, value);
        else if (!ignoreNull)
            writer.WriteNull(name);
    }

    private static void WriteMetadata(Utf8JsonWriter writer, IReadOnlyDictionary<string, object> metadata, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        foreach (var (key, value) in metadata)
        {
            writer.WritePropertyName(options.DictionaryKeyPolicy?.ConvertName(key) ?? key);

            switch (value)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                // Deserialized metadata holds JsonElement or JsonNode values; writing them directly keeps round trips
                // working without registering those types in a source-generated context.
                case JsonElement element:
                    element.WriteTo(writer);
                    break;
                case JsonNode node:
                    node.WriteTo(writer, options);
                    break;
                default:
                    JsonSerializer.Serialize(writer, value, options.GetTypeInfo(value.GetType()));
                    break;
            }
        }

        writer.WriteEndObject();
    }

    private readonly struct PropertyName
    {
        public PropertyName(JsonSerializerOptions options, string name)
        {
            Name = options.PropertyNamingPolicy?.ConvertName(name) ?? name;
            Encoded = JsonEncodedText.Encode(Name, options.Encoder);
            Utf8 = Encoding.UTF8.GetBytes(Name);
        }

        public string Name { get; }

        public JsonEncodedText Encoded { get; }

        public byte[] Utf8 { get; }
    }

    private sealed class PropertyNames(JsonSerializerOptions options)
    {
        public JsonSerializerOptions Options { get; } = options;

        public PropertyName[] Error { get; } =
        [
            new(options, nameof(ErrorOr.Error.Code)),
            new(options, nameof(ErrorOr.Error.Description)),
            new(options, nameof(ErrorOr.Error.Type)),
            new(options, nameof(ErrorOr.Error.Metadata)),
            new(options, nameof(ErrorOr.Error.Origin)),
        ];

        public PropertyName[] Origin { get; } =
        [
            new(options, nameof(ErrorOrigin.FilePath)),
            new(options, nameof(ErrorOrigin.LineNumber)),
            new(options, nameof(ErrorOrigin.MemberName)),
        ];
    }
}
