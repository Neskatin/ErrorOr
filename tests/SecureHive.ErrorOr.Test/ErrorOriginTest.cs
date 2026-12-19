using System.Runtime.CompilerServices;
using System.Text.Json;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOrigin))]
public class ErrorOriginTest
{
    [Fact]
    public void Factories_DefaultCallerParameters_CaptureCreationLocation()
    {
        // Arrange
        var expected = new ErrorOrigin("ErrorCreation.cs", 100, nameof(Factories_DefaultCallerParameters_CaptureCreationLocation));

        // Act
#line 100 "ErrorCreation.cs"
        var failure = Error.Failure();
#line 100 "ErrorCreation.cs"
        var unexpected = Error.Unexpected();
#line 100 "ErrorCreation.cs"
        var validation = Error.Validation();
#line 100 "ErrorCreation.cs"
        var conflict = Error.Conflict();
#line 100 "ErrorCreation.cs"
        var notFound = Error.NotFound();
#line 100 "ErrorCreation.cs"
        var unauthorized = Error.Unauthorized();
#line 100 "ErrorCreation.cs"
        var forbidden = Error.Forbidden();
#line default

        // Assert
        Error[] errors = [failure, unexpected, validation, conflict, notFound, unauthorized, forbidden];
        Assert.All(errors, error =>
        {
            Assert.Equal(expected.FilePath, Path.GetFileName(error.Origin.FilePath));
            Assert.Equal(expected.LineNumber, error.Origin.LineNumber);
            Assert.Equal(expected.MemberName, error.Origin.MemberName);
        });
    }

    [Fact]
    public void Failure_ForwardedCallerParameters_CapturesWrapperCaller()
    {
        // Arrange
        var expected = new ErrorOrigin("WrapperCaller.cs", 200, nameof(Failure_ForwardedCallerParameters_CapturesWrapperCaller));

        // Act
#line 200 "WrapperCaller.cs"
        var error = CreateFailure();
#line default

        // Assert
        Assert.Equal(expected.FilePath, Path.GetFileName(error.Origin.FilePath));
        Assert.Equal(expected.LineNumber, error.Origin.LineNumber);
        Assert.Equal(expected.MemberName, error.Origin.MemberName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Equals_DifferentOrigins_PreservesEqualityAndHashCode(bool includeMetadata)
    {
        // Arrange
        var metadata = includeMetadata ? new Dictionary<string, object> { ["id"] = 42 } : null;
        var first = Error.Failure(metadata: metadata, filePath: "First.cs", lineNumber: 10, memberName: "First");
        var second = Error.Failure(metadata: metadata, filePath: "Second.cs", lineNumber: 20, memberName: "Second");

        // Act
        var equal = first.Equals(second);
        var sameHashCode = first.GetHashCode() == second.GetHashCode();

        // Assert
        Assert.NotEqual(first.Origin, second.Origin);
        Assert.True(equal);
        Assert.True(first == second);
        Assert.True(sameHashCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Serialize_ErrorWithOrigin_ExcludesOrigin(bool useWebDefaults)
    {
        // Arrange
        var error = Error.NotFound(filePath: "/private/source/UserService.cs", lineNumber: 87, memberName: "GetUserAsync");
        var options = new JsonSerializerOptions(useWebDefaults ? JsonSerializerDefaults.Web : JsonSerializerDefaults.General);

        // Act
        var json = JsonSerializer.Serialize(error, options);
        using var document = JsonDocument.Parse(json);

        // Assert
        Assert.False(document.RootElement.TryGetProperty(useWebDefaults ? "origin" : "Origin", out _));
        Assert.Equal(error.Code, document.RootElement.GetProperty(useWebDefaults ? "code" : "Code").GetString());
        Assert.DoesNotContain("/private/source", json);
        Assert.DoesNotContain("GetUserAsync", json);
    }

    [Fact]
    public void ToString_SourceLocation_FormatsDiagnosticInformation()
    {
        // Arrange
        var origin = new ErrorOrigin("UserService.cs", 87, "GetUserAsync");

        // Act
        var text = origin.ToString();

        // Assert
        Assert.Equal("UserService.cs:87 in GetUserAsync", text);
    }

    [Fact]
    public void Origin_DefaultError_HasNoSourceInformation()
    {
        // Arrange
        var error = default(Error);

        // Act
        var origin = error.Origin;

        // Assert
        Assert.Null(origin.FilePath);
        Assert.Equal(0, origin.LineNumber);
        Assert.Null(origin.MemberName);
    }

    private static Error CreateFailure(
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) => Error.Failure(filePath: filePath, lineNumber: lineNumber, memberName: memberName);
}
