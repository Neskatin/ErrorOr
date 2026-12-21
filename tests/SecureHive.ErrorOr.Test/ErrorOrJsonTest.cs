using System.Text.Json;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOrJsonConverter<>))]
public class ErrorOrJsonTest
{
    private static readonly JsonSerializerOptions _web = JsonSerializerOptions.Web;

    [Fact]
    public void Serialize_SuccessResult_WritesValueProperty()
    {
        // Arrange
        ErrorOr<int> result = 5;

        // Act
        var json = JsonSerializer.Serialize(result, _web);

        // Assert
        Assert.Equal("""{"value":5}""", json);
    }

    [Fact]
    public void Serialize_ErrorResult_WritesErrorsProperty()
    {
        // Arrange
        ErrorOr<int> result = Error.NotFound("User.NotFound", "User was not found.");

        // Act
        var json = JsonSerializer.Serialize(result, _web);

        // Assert
        Assert.Equal(
            """{"errors":[{"code":"User.NotFound","description":"User was not found.","type":"NotFound","metadata":null}]}""",
            json);
    }

    [Fact]
    public void Serialize_DefaultNamingPolicy_UsesPascalCaseNames()
    {
        // Arrange
        ErrorOr<int> result = 5;

        // Act
        var json = JsonSerializer.Serialize(result);

        // Assert
        Assert.Equal("""{"Value":5}""", json);
    }

    [Fact]
    public void Deserialize_SuccessJson_ReturnsSuccessResult()
    {
        // Arrange
        var person = new Person("Ada", 36);
        var json = JsonSerializer.Serialize<ErrorOr<Person>>(person, _web);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<Person>>(json, _web);

        // Assert
        Assert.False(result.IsError);
        Assert.Equal(person, result.Value);
    }

    [Fact]
    public void Deserialize_ErrorJson_ReturnsEqualErrors()
    {
        // Arrange
        ErrorOr<Person> original = new List<Error>
        {
            Error.Validation("Name.Empty", "Name must not be empty."),
            Error.Conflict("Name.Taken", "Name is taken."),
        };
        var json = JsonSerializer.Serialize(original, _web);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<Person>>(json, _web);

        // Assert
        Assert.Equal(original, result);
    }

    [Fact]
    public void Deserialize_DifferentPropertyCasing_ReadsCaseInsensitively()
    {
        // Arrange
        const string json = """{"VALUE":5}""";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>>(json, _web);

        // Assert
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public void Deserialize_UnknownProperty_IsIgnored()
    {
        // Arrange
        const string json = """{"traceId":"abc","value":5}""";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>>(json, _web);

        // Assert
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public void Deserialize_UnknownPropertyWithDisallow_ThrowsJsonException()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        const string json = """{"traceId":"abc","value":5}""";

        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<ErrorOr<int>>(json, options));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Theory]
    [InlineData("""{"errors":[]}""")]
    [InlineData("""{"errors":null}""")]
    [InlineData("""{"value":null}""")]
    [InlineData("""{"value":"a","errors":[{"code":"X"}]}""")]
    [InlineData("""{"value":"a","value":"b"}""")]
    [InlineData("\"a\"")]
    [InlineData("null")]
    public void Deserialize_InvalidJson_ThrowsJsonException(string json)
    {
        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<ErrorOr<string>>(json, _web));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void Deserialize_EmptyObject_ReturnsDefault()
    {
        // Arrange
        const string json = "{}";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<string>>(json, _web);

        // Assert
        Assert.Equal(default, result);
    }

    [Fact]
    public void Serialize_DefaultReferenceTypeResult_WritesEmptyObject()
    {
        // Arrange
        var result = default(ErrorOr<string>);

        // Act
        var json = JsonSerializer.Serialize(result, _web);

        // Assert
        Assert.Equal("{}", json);
    }

    [Fact]
    public void Deserialize_NullableResultNull_ReturnsNull()
    {
        // Arrange
        const string json = "null";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>?>(json, _web);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void Deserialize_ResultAsProperty_RoundTrips()
    {
        // Arrange
        var envelope = new Envelope(42, Error.NotFound("User.NotFound", "User was not found."));
        var json = JsonSerializer.Serialize(envelope, _web);

        // Act
        var result = JsonSerializer.Deserialize<Envelope>(json, _web);

        // Assert
        Assert.Equal("""{"success":{"value":42},"failure":{"errors":[{"code":"User.NotFound","description":"User was not found.","type":"NotFound","metadata":null}]}}""", json);
        Assert.Equal(envelope, result);
    }

    [Fact]
    public void Serialize_TwoValueSecondCase_WritesCasePositionProperty()
    {
        // Arrange
        ErrorOr<Created, Updated> result = Result.Updated;

        // Act
        var json = JsonSerializer.Serialize(result, _web);

        // Assert
        Assert.Equal("""{"value2":{}}""", json);
    }

    [Fact]
    public void Deserialize_TwoValueSameJsonKind_PreservesCase()
    {
        // Arrange
        var original = ErrorOr<int, long>.Success(7L);
        var json = JsonSerializer.Serialize(original, _web);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int, long>>(json, _web);

        // Assert
        Assert.Equal("""{"value2":7}""", json);
        Assert.Equal(original, result);
        Assert.NotEqual(ErrorOr<int, long>.Success(7), result);
    }

    [Fact]
    public void Deserialize_TwoValueDefault_RoundTripsAsDefault()
    {
        // Arrange
        var json = JsonSerializer.Serialize(default(ErrorOr<int, string>), _web);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int, string>>(json, _web);

        // Assert
        Assert.Equal("{}", json);
        Assert.Equal(default, result);
    }

    [Theory]
    [InlineData(1, """{"value1":1}""")]
    [InlineData(2, """{"value2":"two"}""")]
    [InlineData(3, """{"value3":{"name":"Ada","age":36}}""")]
    [InlineData(4, """{"value4":[1,2]}""")]
    [InlineData(0, """{"errors":[{"code":"General.Unexpected","description":"An unexpected error has occurred.","type":"Unexpected","metadata":null}]}""")]
    public void Serialize_FourValueResult_RoundTripsEachCase(int caseNumber, string expectedJson)
    {
        // Arrange
        ErrorOr<int, string, Person, int[]> original = caseNumber switch
        {
            1 => 1,
            2 => "two",
            3 => new Person("Ada", 36),
            4 => new[] { 1, 2 },
            _ => Error.Unexpected(),
        };

        // Act
        var json = JsonSerializer.Serialize(original, _web);
        var result = JsonSerializer.Deserialize<ErrorOr<int, string, Person, int[]>>(json, _web);

        // Assert
        Assert.Equal(expectedJson, json);
        Assert.Equal(json, JsonSerializer.Serialize(result, _web));
    }

    [Fact]
    public void Deserialize_ThreeValueThirdCase_ReturnsThirdCase()
    {
        // Arrange
        const string json = """{"value3":"2f1b6c7e-55f3-4b8a-9d1e-0c9a7e5b3f21"}""";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int, string, Guid>>(json, _web);

        // Assert
        Assert.Equal(ErrorOr<int, string, Guid>.Success(Guid.Parse("2f1b6c7e-55f3-4b8a-9d1e-0c9a7e5b3f21")), result);
    }

    [Fact]
    public void Serialize_ErrorType_WritesName()
    {
        // Arrange
        var error = Error.Forbidden("Access.Denied");

        // Act
        var json = JsonSerializer.Serialize(error, _web);

        // Assert
        Assert.Contains("\"type\":\"Forbidden\"", json);
    }

    [Fact]
    public void Deserialize_ErrorJson_RestoresAllProperties()
    {
        // Arrange
        const string json = """{"code":"User.NotFound","description":"User was not found.","type":"NotFound"}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        Assert.Equal(Error.NotFound("User.NotFound", "User was not found."), error);
        Assert.Equal(default, error.Origin);
    }

    [Fact]
    public void Deserialize_ErrorWithMetadata_ReadsValuesAsJsonElement()
    {
        // Arrange
        const string json = """{"code":"Order.Limit","description":"Too many.","type":"Failure","metadata":{"max":100}}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        var max = Assert.IsType<JsonElement>(error.Metadata!["max"]);
        Assert.Equal(100, max.GetInt32());
    }

    [Fact]
    public void Deserialize_ErrorsWithNullMetadataValue_ReturnsEqualErrors()
    {
        // Arrange
        const string json = """{"code":"Order.Limit","description":"Too many.","type":"Failure","metadata":{"max":null}}""";

        // Act
        var error1 = JsonSerializer.Deserialize<Error>(json, _web);
        var error2 = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        Assert.Equal(error1, error2);
    }

    [Fact]
    public void Deserialize_NumberAsStringWithAllowReadingFromString_ReturnsSuccessResult()
    {
        // Arrange
        const string json = """{"value":"5"}""";

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>>(json, _web);

        // Assert
        Assert.False(result.IsError);
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public void Serialize_NumberWithWriteAsString_WritesValueAsString()
    {
        // Arrange
        ErrorOr<int> result = 5;
        var options = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.WriteAsString };

        // Act
        var json = JsonSerializer.Serialize(result, options);

        // Assert
        Assert.Equal("""{"Value":"5"}""", json);
    }

    [Fact]
    public void Serialize_TwoValueNumberWithWriteAsString_RoundTripsAsString()
    {
        // Arrange
        var result = ErrorOr<int, string>.Success(5);
        var options = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString };

        // Act
        var json = JsonSerializer.Serialize(result, options);
        var roundTripped = JsonSerializer.Deserialize<ErrorOr<int, string>>(json, options);

        // Assert
        Assert.Equal("""{"Value1":"5"}""", json);
        Assert.Equal(result, roundTripped);
    }

    [Fact]
    public void Deserialize_ErrorWithoutCode_UsesEmptyStrings()
    {
        // Arrange
        const string json = """{"type":"Validation"}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        Assert.Equal(string.Empty, error.Code);
        Assert.Equal(string.Empty, error.Description);
        Assert.Equal(ErrorType.Validation, error.Type);
    }

    [Fact]
    public void Write_SameConverterDifferentOptions_UsesNamesOfEachOptions()
    {
        // Arrange
        var converter = new ErrorOrJsonConverter<int, string>();
        var result = ErrorOr<int, string>.Success("a");
        var pascal = new JsonSerializerOptions(JsonSerializerOptions.Default);
        var upper = new JsonSerializerOptions(JsonSerializerOptions.Default) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper };

        // Act
        var first = Write(converter, result, _web);
        var second = Write(converter, result, upper);
        var third = Write(converter, result, pascal);

        // Assert
        Assert.Equal("""{"value2":"a"}""", first);
        Assert.Equal("""{"VALUE2":"a"}""", second);
        Assert.Equal("""{"Value2":"a"}""", third);
    }

    [Fact]
    public void Serialize_SourceGeneratedMultiValueResult_RoundTripsEachCase()
    {
        // Arrange
        var context = ErrorOrJsonTestContext.Default;
        var first = ErrorOr<int, Person>.Success(5);
        var second = ErrorOr<int, Person>.Success(new Person("Ada", 36));
        ErrorOr<int, Person> failure = Error.Conflict("User.Exists", "User already exists.");

        // Act
        var firstJson = JsonSerializer.Serialize(first, context.ErrorOrInt32Person);
        var secondJson = JsonSerializer.Serialize(second, context.ErrorOrInt32Person);
        var failureJson = JsonSerializer.Serialize(failure, context.ErrorOrInt32Person);

        // Assert
        Assert.Equal("""{"Value1":5}""", firstJson);
        Assert.Equal("""{"Value2":{"Name":"Ada","Age":36}}""", secondJson);
        Assert.Equal(first, JsonSerializer.Deserialize(firstJson, context.ErrorOrInt32Person));
        Assert.Equal(second, JsonSerializer.Deserialize(secondJson, context.ErrorOrInt32Person));
        Assert.Equal(failure, JsonSerializer.Deserialize(failureJson, context.ErrorOrInt32Person));
    }

    private static string Write<T>(JsonConverter<T> converter, T value, JsonSerializerOptions options)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
            converter.Write(writer, value, options);

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    public sealed record Person(string Name, int Age);

    public sealed record Envelope(ErrorOr<int> Success, ErrorOr<int> Failure);
}

[JsonSerializable(typeof(ErrorOr<int, ErrorOrJsonTest.Person>))]
[JsonSerializable(typeof(ErrorOrJsonTest.Person))]
[JsonSerializable(typeof(Error[]))]
[JsonSerializable(typeof(int))]
internal sealed partial class ErrorOrJsonTestContext : JsonSerializerContext;
