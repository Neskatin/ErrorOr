using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorJsonConverter))]
public class ErrorJsonConverterTest
{
    private static readonly JsonSerializerOptions _web = JsonSerializerOptions.Web;

    private static readonly JsonSerializerOptions _webWithOrigin = new(JsonSerializerDefaults.Web)
    {
        Converters = { new ErrorJsonConverter { IncludeOrigin = true } },
    };

    private static readonly JsonSerializerOptions _sourceGenerated = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = ErrorJsonTestContext.Default,
    };

    private static readonly JsonSerializerOptions _sourceGeneratedWithOrigin = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = ErrorJsonTestContext.Default,
        Converters = { new ErrorJsonConverter { IncludeOrigin = true } },
    };

    [Fact]
    public void Serialize_IncludeOrigin_WritesOrigin()
    {
        // Arrange
        var error = Error.NotFound("User.NotFound", "User was not found.", filePath: "/src/UserService.cs", lineNumber: 87, memberName: "GetUserAsync");

        // Act
        var json = JsonSerializer.Serialize(error, _webWithOrigin);

        // Assert
        Assert.Equal(
            """{"code":"User.NotFound","description":"User was not found.","type":"NotFound","metadata":null,"origin":{"filePath":"/src/UserService.cs","lineNumber":87,"memberName":"GetUserAsync"}}""",
            json);
    }

    [Fact]
    public void Deserialize_IncludeOrigin_RestoresOrigin()
    {
        // Arrange
        var error = Error.Conflict(filePath: "/src/OrderService.cs", lineNumber: 12, memberName: "PlaceAsync");
        var json = JsonSerializer.Serialize(error, _webWithOrigin);

        // Act
        var result = JsonSerializer.Deserialize<Error>(json, _webWithOrigin);

        // Assert
        Assert.Equal(error, result);
        Assert.Equal(error.Origin, result.Origin);
    }

    [Fact]
    public void Serialize_IncludeOriginDefaultOrigin_OmitsOrigin()
    {
        // Arrange
        const string json = """{"code":"A","description":"B","type":"Failure"}""";
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Act
        var result = JsonSerializer.Serialize(error, _webWithOrigin);

        // Assert
        Assert.DoesNotContain("origin", result);
    }

    [Fact]
    public void Deserialize_OriginWithoutIncludeOrigin_IgnoresOrigin()
    {
        // Arrange
        const string json = """{"code":"A","description":"B","type":"Failure","origin":{"filePath":"/src/A.cs","lineNumber":1,"memberName":"M"}}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        Assert.Equal("A", error.Code);
        Assert.Equal(default, error.Origin);
    }

    [Fact]
    public void Serialize_ErrorResultWithIncludeOrigin_WritesOriginForEachError()
    {
        // Arrange
        ErrorOr<int> result = new List<Error>
        {
            Error.Validation(filePath: "/src/A.cs", lineNumber: 1, memberName: "First"),
            Error.Validation(filePath: "/src/B.cs", lineNumber: 2, memberName: "Second"),
        };

        // Act
        var json = JsonSerializer.Serialize(result, _webWithOrigin);
        var roundTripped = JsonSerializer.Deserialize<ErrorOr<int>>(json, _webWithOrigin);

        // Assert
        Assert.Equal(result.Errors.Select(x => x.Origin), roundTripped.Errors.Select(x => x.Origin));
    }

    [Fact]
    public void Serialize_IgnoreNullValues_OmitsNullProperties()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        var error = Error.NotFound("User.NotFound", "User was not found.");

        // Act
        var json = JsonSerializer.Serialize(error, options);

        // Assert
        Assert.Equal("""{"code":"User.NotFound","description":"User was not found.","type":"NotFound"}""", json);
    }

    [Fact]
    public void Serialize_Metadata_UsesDictionaryKeyPolicy()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { DictionaryKeyPolicy = JsonNamingPolicy.CamelCase };
        var error = Error.Failure(metadata: new() { ["MaxItems"] = 100, ["Name"] = "Ada" });

        // Act
        var json = JsonSerializer.Serialize(error, options);

        // Assert
        Assert.Contains("""
                        "metadata":{"maxItems":100,"name":"Ada"}
                        """, json);
    }

    [Fact]
    public void Deserialize_MetadataJsonElement_RoundTrips()
    {
        // Arrange
        const string json = """{"code":"A","description":"B","type":"Failure","metadata":{"max":100,"tags":["a","b"],"none":null}}""";
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Act
        var result = JsonSerializer.Serialize(error, _web);

        // Assert
        Assert.Equal(json, result);
        Assert.Null(error.Metadata!["none"]);
    }

    [Fact]
    public void Deserialize_UnknownTypeHandlingJsonNode_ReadsMetadataAsJsonNode()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { UnknownTypeHandling = JsonUnknownTypeHandling.JsonNode };
        const string json = """{"code":"A","description":"B","type":"Failure","metadata":{"max":100}}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, options);

        // Assert
        var max = Assert.IsAssignableFrom<JsonNode>(error.Metadata!["max"]);
        Assert.Equal(100, max.GetValue<int>());
    }

    [Theory]
    [InlineData("\"notFound\"", ErrorType.NotFound)]
    [InlineData("\"FORBIDDEN\"", ErrorType.Forbidden)]
    [InlineData("3", ErrorType.Conflict)]
    public void Deserialize_ErrorTypeValue_ReadsType(string typeJson, ErrorType expected)
    {
        // Arrange
        var json = $$"""{"code":"A","description":"B","type":{{typeJson}}}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _web);

        // Assert
        Assert.Equal(expected, error.Type);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"type":"Bogus"}""")]
    [InlineData("""{"type":true}""")]
    [InlineData("""{"code":5}""")]
    [InlineData("""{"metadata":[]}""")]
    public void Deserialize_InvalidJson_ThrowsJsonException(string json)
    {
        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<Error>(json, _web));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Theory]
    [InlineData("""{"origin":{"lineNumber":"1"}}""")]
    [InlineData("""{"origin":5}""")]
    public void Deserialize_IncludeOriginInvalidOrigin_ThrowsJsonException(string json)
    {
        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<Error>(json, _webWithOrigin));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void Deserialize_OriginWithDisallowedUnmappedMembers_ThrowsJsonException()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        const string json = """{"code":"A","origin":{"lineNumber":1}}""";

        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<Error>(json, options));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void Deserialize_DuplicatePropertyWithDuplicatesDisallowed_ThrowsJsonException()
    {
        // Arrange
        var options = new JsonSerializerOptions(_web) { AllowDuplicateProperties = false };
        const string json = """{"code":"A","code":"B"}""";

        // Act
        var exception = Record.Exception(() => JsonSerializer.Deserialize<Error>(json, options));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void Deserialize_CaseSensitiveOptions_IgnoresDifferentCasing()
    {
        // Arrange
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = false };
        const string json = """{"code":"A","Code":"B"}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, options);

        // Assert
        Assert.Equal("B", error.Code);
    }

    [Fact]
    public void Deserialize_SourceGeneratedContext_RestoresError()
    {
        // Arrange
        const string json = """{"code":"User.NotFound","description":"User was not found.","type":"NotFound","metadata":{"id":5}}""";

        // Act
        var error = JsonSerializer.Deserialize<Error>(json, _sourceGenerated);

        // Assert
        Assert.Equal("User.NotFound", error.Code);
        Assert.Equal("User was not found.", error.Description);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Equal(5, Assert.IsType<JsonElement>(error.Metadata!["id"]).GetInt32());
    }

    [Fact]
    public void Serialize_SourceGeneratedContext_ExcludesOrigin()
    {
        // Arrange
        var error = Error.NotFound("User.NotFound", "User was not found.", new() { ["id"] = 5 }, "/private/source/UserService.cs", 87, "GetUserAsync");

        // Act
        var json = JsonSerializer.Serialize(error, _sourceGenerated);

        // Assert
        Assert.Equal("""{"code":"User.NotFound","description":"User was not found.","type":"NotFound","metadata":{"id":5}}""", json);
    }

    [Fact]
    public void Deserialize_SourceGeneratedContextWithIncludeOrigin_RestoresOrigin()
    {
        // Arrange
        ErrorOr<int> original = Error.Unexpected(filePath: "/src/Worker.cs", lineNumber: 42, memberName: "RunAsync");
        var json = JsonSerializer.Serialize(original, _sourceGeneratedWithOrigin);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>>(json, _sourceGeneratedWithOrigin);

        // Assert
        Assert.Contains("\"origin\":", json);
        Assert.Equal(original, result);
        Assert.Equal(original.FirstError.Origin, result.FirstError.Origin);
    }

    [Fact]
    public void Deserialize_SourceGeneratedErrorResult_RoundTrips()
    {
        // Arrange
        ErrorOr<int> original = Error.Validation("Name.Empty", "Name must not be empty.");
        var json = JsonSerializer.Serialize(original, _sourceGenerated);

        // Act
        var result = JsonSerializer.Deserialize<ErrorOr<int>>(json, _sourceGenerated);

        // Assert
        Assert.Equal(original, result);
    }
}

[JsonSerializable(typeof(Error))]
[JsonSerializable(typeof(Error[]))]
[JsonSerializable(typeof(ErrorOr<int>))]
[JsonSerializable(typeof(int))]
internal sealed partial class ErrorJsonTestContext : JsonSerializerContext;
