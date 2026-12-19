using Xunit.Sdk;

namespace SecureHive.ErrorOr.Xunit.Test;

[TestSubject(typeof(ErrorOrExtensions))]
public class ErrorOrExtensionsTest(ITestOutputHelper output)
{
    [Fact]
    public void ThrowIfErrorResult_SuccessResult_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> errorOr = "some value";

        // Act
        var exception = Record.Exception(() => errorOr.ThrowIfErrorResult());

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ThrowIfErrorResult_SingleError_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Validation("Field.Invalid", "The field is invalid.");

        // Act
        var exception = Assert.Throws<XunitException>(() => errorOr.ThrowIfErrorResult());

        // Assert
        output.WriteLine(exception.Message);
    }

    [Fact]
    public void ThrowIfErrorResult_MultipleErrors_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = new List<Error>
        {
            Error.Validation("Field.Invalid", "The field is invalid."),
            Error.NotFound("Item.NotFound", "The item was not found.")
        };

        // Act
        var exception = Assert.Throws<XunitException>(() => errorOr.ThrowIfErrorResult());

        // Assert
        output.WriteLine(exception.Message);
    }

    [Fact]
    public void ThrowIfErrorResult_ErrorWithMetadata_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int> errorOr = Error.Failure(
            "General.Failure",
            "Something failed.",
            new() { { "key", "value" } }
        );

        // Act
        var exception = Assert.Throws<XunitException>(() => errorOr.ThrowIfErrorResult());

        // Assert
        output.WriteLine(exception.Message);
    }

    [Fact]
    public void ThrowIfErrorResult_ErrorWithoutMetadata_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<int> errorOr = Error.Unexpected();

        // Act
        var exception = Assert.Throws<XunitException>(() => errorOr.ThrowIfErrorResult());

        // Assert
        output.WriteLine(exception.Message);
    }
}
