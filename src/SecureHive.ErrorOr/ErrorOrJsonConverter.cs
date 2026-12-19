using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace SecureHive.ErrorOr;

/// <summary>
/// Reads and writes <see cref="ErrorOr{TValue}"/> in the tagged ErrorOr JSON format.
/// </summary>
/// <remarks>
/// The converter is applied automatically through <see cref="JsonConverterAttribute"/> on <see cref="ErrorOr{TValue}"/>,
/// so no registration is required. It works the same with reflection-based and source-generated
/// (<see cref="JsonSerializerContext"/>) serialization, including Native AOT. With a source-generated context, also
/// annotate <typeparamref name="TValue"/> and <c>Error[]</c> with <see cref="JsonSerializableAttribute"/>.
/// A result is written as <c>{"value": ...}</c>, <c>{"errors": [...]}</c>, or <c>{}</c> for a <see langword="default"/>
/// instance that holds neither a value nor errors. Property names follow <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>.
/// </remarks>
/// <typeparam name="TValue">The type of the success value.</typeparam>
public sealed class ErrorOrJsonConverter<TValue> : JsonConverter<ErrorOr<TValue>>
{
    private readonly ErrorOrJsonFormat _format = new(ErrorOrJsonFormat.SingleValueNames);
    private JsonTypeInfo<TValue>? _valueTypeInfo;

    /// <inheritdoc />
    public override ErrorOr<TValue> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ErrorOrJsonFormat.EnsureStartObject(ref reader, typeToConvert);

        var result = default(ErrorOr<TValue>);
        var found = false;

        while (_format.ReadNextCase(ref reader, typeToConvert, options, ref found) is var caseNumber and >= 0)
        {
            result = caseNumber == 0
                ? ErrorOr<TValue>.Failure(_format.ReadErrors(ref reader, typeToConvert, options))
                : ErrorOr<TValue>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _valueTypeInfo));
        }

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ErrorOr<TValue> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        if (value.ErrorArray is { } errors)
            _format.WriteErrors(writer, options, errors);
        else if (value.HasSuccessValue)
            _format.WriteValue(writer, options, 1, value.RawValue!, ref _valueTypeInfo);
        else
            ErrorOrJsonFormat.WriteEmpty(writer);
    }
}

/// <summary>
/// Reads and writes <see cref="ErrorOr{T1, T2}"/> in the tagged ErrorOr JSON format.
/// </summary>
/// <remarks>
/// The converter is applied automatically through <see cref="JsonConverterAttribute"/> on <see cref="ErrorOr{T1, T2}"/>,
/// so no registration is required. It works the same with reflection-based and source-generated
/// (<see cref="JsonSerializerContext"/>) serialization, including Native AOT. With a source-generated context, also
/// annotate each success type and <c>Error[]</c> with <see cref="JsonSerializableAttribute"/>.
/// A result is written as <c>{"value1": ...}</c> or <c>{"value2": ...}</c> (named after the case position),
/// <c>{"errors": [...]}</c>, or <c>{}</c> for a <see langword="default"/> instance.
/// </remarks>
/// <typeparam name="T1">The type of the first possible success value.</typeparam>
/// <typeparam name="T2">The type of the second possible success value.</typeparam>
public sealed class ErrorOrJsonConverter<T1, T2> : JsonConverter<ErrorOr<T1, T2>>
{
    private readonly ErrorOrJsonFormat _format = new(ErrorOrJsonFormat.TwoValueNames);
    private JsonTypeInfo<T1>? _typeInfo1;
    private JsonTypeInfo<T2>? _typeInfo2;

    /// <inheritdoc />
    public override ErrorOr<T1, T2> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ErrorOrJsonFormat.EnsureStartObject(ref reader, typeToConvert);

        var result = default(ErrorOr<T1, T2>);
        var found = false;

        while (_format.ReadNextCase(ref reader, typeToConvert, options, ref found) is var caseNumber and >= 0)
        {
            result = caseNumber switch
            {
                0 => ErrorOr<T1, T2>.Failure(_format.ReadErrors(ref reader, typeToConvert, options)),
                1 => ErrorOr<T1, T2>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo1)),
                _ => ErrorOr<T1, T2>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo2)),
            };
        }

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ErrorOr<T1, T2> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        switch (value.Index)
        {
            case 1:
                _format.WriteValue(writer, options, 1, value.RawValue1!, ref _typeInfo1);
                break;
            case 2:
                _format.WriteValue(writer, options, 2, value.RawValue2!, ref _typeInfo2);
                break;
            default:
                _format.WriteErrorsOrEmpty(writer, options, value.ErrorArray);
                break;
        }
    }
}

/// <summary>
/// Reads and writes <see cref="ErrorOr{T1, T2, T3}"/> in the tagged ErrorOr JSON format.
/// </summary>
/// <remarks>
/// The converter is applied automatically through <see cref="JsonConverterAttribute"/> on <see cref="ErrorOr{T1, T2, T3}"/>,
/// so no registration is required. It works the same with reflection-based and source-generated
/// (<see cref="JsonSerializerContext"/>) serialization, including Native AOT. With a source-generated context, also
/// annotate each success type and <c>Error[]</c> with <see cref="JsonSerializableAttribute"/>.
/// A result is written as <c>{"value1": ...}</c> to <c>{"value3": ...}</c> (named after the case position),
/// <c>{"errors": [...]}</c>, or <c>{}</c> for a <see langword="default"/> instance.
/// </remarks>
/// <typeparam name="T1">The type of the first possible success value.</typeparam>
/// <typeparam name="T2">The type of the second possible success value.</typeparam>
/// <typeparam name="T3">The type of the third possible success value.</typeparam>
public sealed class ErrorOrJsonConverter<T1, T2, T3> : JsonConverter<ErrorOr<T1, T2, T3>>
{
    private readonly ErrorOrJsonFormat _format = new(ErrorOrJsonFormat.ThreeValueNames);
    private JsonTypeInfo<T1>? _typeInfo1;
    private JsonTypeInfo<T2>? _typeInfo2;
    private JsonTypeInfo<T3>? _typeInfo3;

    /// <inheritdoc />
    public override ErrorOr<T1, T2, T3> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ErrorOrJsonFormat.EnsureStartObject(ref reader, typeToConvert);

        var result = default(ErrorOr<T1, T2, T3>);
        var found = false;

        while (_format.ReadNextCase(ref reader, typeToConvert, options, ref found) is var caseNumber and >= 0)
        {
            result = caseNumber switch
            {
                0 => ErrorOr<T1, T2, T3>.Failure(_format.ReadErrors(ref reader, typeToConvert, options)),
                1 => ErrorOr<T1, T2, T3>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo1)),
                2 => ErrorOr<T1, T2, T3>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo2)),
                _ => ErrorOr<T1, T2, T3>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo3)),
            };
        }

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ErrorOr<T1, T2, T3> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        switch (value.Index)
        {
            case 1:
                _format.WriteValue(writer, options, 1, value.RawValue1!, ref _typeInfo1);
                break;
            case 2:
                _format.WriteValue(writer, options, 2, value.RawValue2!, ref _typeInfo2);
                break;
            case 3:
                _format.WriteValue(writer, options, 3, value.RawValue3!, ref _typeInfo3);
                break;
            default:
                _format.WriteErrorsOrEmpty(writer, options, value.ErrorArray);
                break;
        }
    }
}

/// <summary>
/// Reads and writes <see cref="ErrorOr{T1, T2, T3, T4}"/> in the tagged ErrorOr JSON format.
/// </summary>
/// <remarks>
/// The converter is applied automatically through <see cref="JsonConverterAttribute"/> on <see cref="ErrorOr{T1, T2, T3, T4}"/>,
/// so no registration is required. It works the same with reflection-based and source-generated
/// (<see cref="JsonSerializerContext"/>) serialization, including Native AOT. With a source-generated context, also
/// annotate each success type and <c>Error[]</c> with <see cref="JsonSerializableAttribute"/>.
/// A result is written as <c>{"value1": ...}</c> to <c>{"value4": ...}</c> (named after the case position),
/// <c>{"errors": [...]}</c>, or <c>{}</c> for a <see langword="default"/> instance.
/// </remarks>
/// <typeparam name="T1">The type of the first possible success value.</typeparam>
/// <typeparam name="T2">The type of the second possible success value.</typeparam>
/// <typeparam name="T3">The type of the third possible success value.</typeparam>
/// <typeparam name="T4">The type of the fourth possible success value.</typeparam>
public sealed class ErrorOrJsonConverter<T1, T2, T3, T4> : JsonConverter<ErrorOr<T1, T2, T3, T4>>
{
    private readonly ErrorOrJsonFormat _format = new(ErrorOrJsonFormat.FourValueNames);
    private JsonTypeInfo<T1>? _typeInfo1;
    private JsonTypeInfo<T2>? _typeInfo2;
    private JsonTypeInfo<T3>? _typeInfo3;
    private JsonTypeInfo<T4>? _typeInfo4;

    /// <inheritdoc />
    public override ErrorOr<T1, T2, T3, T4> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ErrorOrJsonFormat.EnsureStartObject(ref reader, typeToConvert);

        var result = default(ErrorOr<T1, T2, T3, T4>);
        var found = false;

        while (_format.ReadNextCase(ref reader, typeToConvert, options, ref found) is var caseNumber and >= 0)
        {
            result = caseNumber switch
            {
                0 => ErrorOr<T1, T2, T3, T4>.Failure(_format.ReadErrors(ref reader, typeToConvert, options)),
                1 => ErrorOr<T1, T2, T3, T4>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo1)),
                2 => ErrorOr<T1, T2, T3, T4>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo2)),
                3 => ErrorOr<T1, T2, T3, T4>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo3)),
                _ => ErrorOr<T1, T2, T3, T4>.Success(ErrorOrJsonFormat.ReadValue(ref reader, options, ref _typeInfo4)),
            };
        }

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ErrorOr<T1, T2, T3, T4> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        switch (value.Index)
        {
            case 1:
                _format.WriteValue(writer, options, 1, value.RawValue1!, ref _typeInfo1);
                break;
            case 2:
                _format.WriteValue(writer, options, 2, value.RawValue2!, ref _typeInfo2);
                break;
            case 3:
                _format.WriteValue(writer, options, 3, value.RawValue3!, ref _typeInfo3);
                break;
            case 4:
                _format.WriteValue(writer, options, 4, value.RawValue4!, ref _typeInfo4);
                break;
            default:
                _format.WriteErrorsOrEmpty(writer, options, value.ErrorArray);
                break;
        }
    }
}

/// <summary>
/// Shared reading and writing logic for the tagged ErrorOr JSON format.
/// </summary>
/// <remarks>
/// The ErrorOr converters are instantiated directly (by the source generator or through <see cref="JsonConverterAttribute"/>)
/// instead of through a <see cref="JsonConverterFactory"/>, so no closed generic type is created at runtime and the
/// converters are Native AOT and trimming safe. Property names and type metadata are resolved on first use and cached
/// for the <see cref="JsonSerializerOptions"/> instance they were resolved for. Case values are read and written by
/// calling their typed converter directly, which avoids boxing and the per-call setup cost of a nested
/// <see cref="JsonSerializer"/> call.
/// </remarks>
internal sealed class ErrorOrJsonFormat(string[] valueNames)
{
    internal static readonly string[] SingleValueNames = ["Value"];
    internal static readonly string[] TwoValueNames = ["Value1", "Value2"];
    internal static readonly string[] ThreeValueNames = ["Value1", "Value2", "Value3"];
    internal static readonly string[] FourValueNames = ["Value1", "Value2", "Value3", "Value4"];

    private PropertyNames? _names;
    private JsonTypeInfo<Error[]>? _errorsTypeInfo;

    public static void EnsureStartObject(ref Utf8JsonReader reader, Type typeToConvert)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Expected a JSON object for '{typeToConvert}', but found '{reader.TokenType}'.");
    }

    /// <summary>
    /// Advances to the value of the next known property, skipping unknown properties.
    /// </summary>
    /// <returns>
    /// 0 for the errors property, the one-based case number of a value property, or -1 at the end of the object.
    /// </returns>
    public int ReadNextCase(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options, ref bool found)
    {
        var names = GetNames(options);

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var caseNumber = names.Match(ref reader, options.PropertyNameCaseInsensitive);

            if (caseNumber < 0)
            {
                if (options.UnmappedMemberHandling == JsonUnmappedMemberHandling.Disallow)
                    throw new JsonException($"The JSON property '{reader.GetString()}' could not be mapped to '{typeToConvert}'.");

                reader.Read();
                reader.Skip();
                continue;
            }

            if (found)
                throw new JsonException($"The JSON object for '{typeToConvert}' must contain exactly one value or errors property.");

            found = true;
            reader.Read();

            return caseNumber;
        }

        return -1;
    }

    public static T ReadValue<T>(ref Utf8JsonReader reader, JsonSerializerOptions options, ref JsonTypeInfo<T>? typeInfo)
    {
        var converter = (JsonConverter<T>)GetTypeInfo(options, ref typeInfo).Converter;
        var value = (reader.TokenType == JsonTokenType.Null && !converter.HandleNull
            ? default
            : converter.Read(ref reader, typeof(T), options)) ?? throw new JsonException($"An ErrorOr value of type '{typeof(T)}' cannot be null.");

        return value;
    }

    public Error[] ReadErrors(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var errors = reader.TokenType == JsonTokenType.Null
            ? null
            : ((JsonConverter<Error[]>)GetTypeInfo(options, ref _errorsTypeInfo).Converter).Read(ref reader, typeof(Error[]), options);
        if (errors is null || errors.Length == 0)
            throw new JsonException($"The errors of '{typeToConvert}' must contain at least one error.");

        return errors;
    }

    public void WriteValue<T>(Utf8JsonWriter writer, JsonSerializerOptions options, int caseNumber, T value, ref JsonTypeInfo<T>? typeInfo)
    {
        var converter = (JsonConverter<T>)GetTypeInfo(options, ref typeInfo).Converter;

        writer.WriteStartObject();
        writer.WritePropertyName(GetNames(options).Values[caseNumber - 1].Encoded);
        converter.Write(writer, value, options);
        writer.WriteEndObject();
    }

    public void WriteErrors(Utf8JsonWriter writer, JsonSerializerOptions options, Error[] errors)
    {
        var converter = (JsonConverter<Error[]>)GetTypeInfo(options, ref _errorsTypeInfo).Converter;

        writer.WriteStartObject();
        writer.WritePropertyName(GetNames(options).Errors.Encoded);
        converter.Write(writer, errors, options);
        writer.WriteEndObject();
    }

    public void WriteErrorsOrEmpty(Utf8JsonWriter writer, JsonSerializerOptions options, Error[]? errors)
    {
        if (errors is not null)
            WriteErrors(writer, options, errors);
        else
            WriteEmpty(writer);
    }

    public static void WriteEmpty(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteEndObject();
    }

    private static JsonTypeInfo<T> GetTypeInfo<T>(JsonSerializerOptions options, ref JsonTypeInfo<T>? cache)
    {
        var typeInfo = cache;
        if (typeInfo is null || !ReferenceEquals(typeInfo.Options, options))
            cache = typeInfo = (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

        return typeInfo;
    }

    private PropertyNames GetNames(JsonSerializerOptions options)
    {
        var names = _names;
        if (names is null || !ReferenceEquals(names.Options, options))
            _names = names = new PropertyNames(options, valueNames);

        return names;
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

    private sealed class PropertyNames
    {
        public PropertyNames(JsonSerializerOptions options, string[] valueNames)
        {
            Options = options;
            Errors = new PropertyName(options, "Errors");
            Values = new PropertyName[valueNames.Length];
            for (var i = 0; i < valueNames.Length; i++)
                Values[i] = new PropertyName(options, valueNames[i]);
        }

        public JsonSerializerOptions Options { get; }

        public PropertyName Errors { get; }

        public PropertyName[] Values { get; }

        /// <returns>-1 for an unknown property, 0 for the errors property, or the one-based case number of a value property.</returns>
        public int Match(ref Utf8JsonReader reader, bool caseInsensitive)
        {
            // Exact UTF-8 comparison first: allocation-free and the common case even with case-insensitive options.
            if (reader.ValueTextEquals(Errors.Utf8))
                return 0;

            for (var i = 0; i < Values.Length; i++)
                if (reader.ValueTextEquals(Values[i].Utf8))
                    return i + 1;

            if (!caseInsensitive)
                return -1;

            var name = reader.GetString();

            if (string.Equals(name, Errors.Name, StringComparison.OrdinalIgnoreCase))
                return 0;

            for (var i = 0; i < Values.Length; i++)
                if (string.Equals(name, Values[i].Name, StringComparison.OrdinalIgnoreCase))
                    return i + 1;

            return -1;
        }
    }
}
