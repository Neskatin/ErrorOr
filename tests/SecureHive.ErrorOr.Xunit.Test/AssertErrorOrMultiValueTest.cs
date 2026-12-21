using Xunit.Sdk;

namespace SecureHive.ErrorOr.Xunit.Test;

[TestSubject(typeof(AssertErrorOr))]
public class AssertErrorOrMultiValueTest(ITestOutputHelper output)
{
    [Fact]
    public void IsError_MultiValueContainsErrors_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Failure();

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsError(errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsError_MultiValueIsSuccessful_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int, string> errorOr = "value";

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsError(errorOr));

        // Assert
        Assert.IsType<XunitException>(exception);
    }

    [Fact]
    public void NotError_MultiValueContainsErrors_ThrowsXunitExceptionWithErrors()
    {
        // Arrange
        ErrorOr<int, string, Guid> errorOr = Error.NotFound("User.NotFound", "User was not found.");

        // Act
        var exception = Assert.Throws<XunitException>(() => AssertErrorOr.NotError(errorOr));

        // Assert
        output.WriteLine(exception.Message);
        Assert.Contains("User.NotFound", exception.Message);
    }

    [Fact]
    public void ErrorsEqual_MultiValueEqualErrors_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> expected = Error.Validation("Name.Empty");
        ErrorOr<int, string> actual = Error.Validation("Name.Empty");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ErrorsEqual_MultiValueDifferentErrors_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int, string> expected = Error.Validation("Name.Empty");
        ErrorOr<int, string> actual = Error.Validation("Name.TooLong");

        // Act
        var exception = Assert.Throws<XunitException>(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        output.WriteLine(exception.Message);
        Assert.Contains("Error at index 0 does not match", exception.Message);
    }

    [Fact]
    public void ContainsError_MultiValueContainsError_DoesNotThrow()
    {
        // Arrange
        var error = Error.Conflict("User.Exists");
        ErrorOr<int, string, Guid, Success> errorOr = new List<Error> { Error.Validation(), error };

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ContainsError(errorOr, error));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsErrorCode_MultiValueMissingCode_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Validation("Name.Empty");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsErrorCode("User.NotFound", errorOr));

        // Assert
        Assert.IsType<XunitException>(exception);
    }

    [Fact]
    public void IsErrorDescription_MultiValueMatchingDescription_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Validation("Name.Empty", "Name must not be empty.");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsErrorDescription("Name must not be empty.", errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ContainsErrorMetadata_MultiValueMatchingMetadata_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Failure(metadata: new() { ["max"] = 100, ["min"] = 1 });

        // Act
        var exception = Record.Exception(() =>
            AssertErrorOr.ContainsErrorMetadata(new Dictionary<string, object> { ["max"] = 100 }, errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsErrorMetadata_MultiValueMatchingMetadata_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Failure(metadata: new() { ["max"] = 100 });

        // Act
        var exception = Record.Exception(() =>
            AssertErrorOr.IsErrorMetadata(new Dictionary<string, object> { ["max"] = 100 }, errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsValue_MultiValueHoldsExpectedCase_ReturnsValue()
    {
        // Arrange
        ErrorOr<int, string, Guid> errorOr = "hello";

        // Act
        var value = AssertErrorOr.IsValue<string>(errorOr);

        // Assert
        Assert.Equal("hello", value);
    }

    [Fact]
    public void IsValue_SingleValueSuccessful_ReturnsValue()
    {
        // Arrange
        ErrorOr<int> errorOr = 42;

        // Act
        var value = AssertErrorOr.IsValue<int>(errorOr);

        // Assert
        Assert.Equal(42, value);
    }

    [Fact]
    public void IsValue_MultiValueHoldsOtherCase_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int, string> errorOr = 42;

        // Act
        var exception = Assert.Throws<XunitException>(() => AssertErrorOr.IsValue<string>(errorOr));

        // Assert
        output.WriteLine(exception.Message);
        Assert.Contains("held a value of type Int32", exception.Message);
    }

    [Fact]
    public void IsValue_MultiValueContainsErrors_ThrowsXunitExceptionWithErrors()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.NotFound("User.NotFound");

        // Act
        var exception = Assert.Throws<XunitException>(() => AssertErrorOr.IsValue<int>(errorOr));

        // Assert
        output.WriteLine(exception.Message);
        Assert.Contains("User.NotFound", exception.Message);
    }

    [Fact]
    public void IsValue_DefaultMultiValue_ThrowsXunitException()
    {
        // Arrange
        var errorOr = default(ErrorOr<int, string>);

        // Act
        var exception = Assert.Throws<XunitException>(() => AssertErrorOr.IsValue<int>(errorOr));

        // Assert
        Assert.Contains("held no value", exception.Message);
    }

    [Fact]
    public void ThrowIfErrorResult_MultiValueContainsErrors_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int, string> errorOr = Error.Unexpected("Db.Down");

        // Act
        var exception = Record.Exception(() => errorOr.ThrowIfErrorResult());

        // Assert
        var xunitException = Assert.IsType<XunitException>(exception);
        Assert.Contains("Db.Down", xunitException.Message);
    }

    [Fact]
    public void ThrowIfErrorResult_MultiValueSuccessful_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> errorOr = 1;

        // Act
        var exception = Record.Exception(() => errorOr.ThrowIfErrorResult());

        // Assert
        Assert.Null(exception);
    }
}
