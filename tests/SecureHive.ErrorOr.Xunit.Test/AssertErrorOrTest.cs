using Xunit.Sdk;

namespace SecureHive.ErrorOr.Xunit.Test;

[TestSubject(typeof(AssertErrorOr))]
public class AssertErrorOrTest(ITestOutputHelper output)
{
    [Fact]
    public void IsError_ErrorOrContainsErrors_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure();

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsError(errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsError_ErrorOrIsSuccessful_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsError(errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void NotError_ErrorOrIsSuccessful_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";

        // Act
        var exception = Record.Exception(() => AssertErrorOr.NotError(errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void NotError_ErrorOrContainsErrors_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure();

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.NotError(errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ErrorsEqual_SameErrors_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> expected = Error.Failure("Code", "Desc");
        ErrorOr<string> actual = Error.Failure("Code", "Desc");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ErrorsEqual_DifferentErrorCounts_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> expected = new List<Error>
        {
            Error.Failure(),
            Error.NotFound()
        };
        ErrorOr<string> actual = Error.Failure();

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ErrorsEqual_DifferentErrorContent_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> expected = Error.Failure("Code.A", "A");
        ErrorOr<string> actual = Error.Failure("Code.B", "B");

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ErrorsEqual_ExpectedIsSuccess_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> expected = "value";
        ErrorOr<string> actual = Error.Failure();

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ErrorsEqual_ActualIsSuccess_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> expected = Error.Failure();
        ErrorOr<string> actual = "value";

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ErrorsEqual_MultipleMatchingErrors_DoesNotThrow()
    {
        // Arrange
        var errors = new List<Error>
        {
            Error.Failure("A", "a"),
            Error.NotFound("B", "b")
        };
        ErrorOr<string> expected = errors;
        ErrorOr<string> actual = errors;

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ErrorsEqual(expected, actual));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ContainsError_ErrorExists_DoesNotThrow()
    {
        // Arrange
        var target = Error.NotFound("NF", "not found");
        ErrorOr<string> errorOr = new List<Error>
        {
            Error.Failure(),
            target
        };

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ContainsError(errorOr, target));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ContainsError_ErrorDoesNotExist_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure();
        var expected = Error.NotFound("NF", "not found");

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsError(errorOr, expected));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ContainsError_SuccessfulResult_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsError(errorOr, Error.Failure()));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorCode_CodeExists_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure("My.Code", "desc");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsErrorCode("My.Code", errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsErrorCode_CodeDoesNotExist_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure("Other.Code", "desc");

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorCode("My.Code", errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorCode_SuccessfulResult_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorCode("My.Code", errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorDescription_DescriptionExists_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure("code", "Expected description");

        // Act
        var exception = Record.Exception(() => AssertErrorOr.IsErrorDescription("Expected description", errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsErrorDescription_DescriptionDoesNotExist_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure("code", "Other description");

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorDescription("Expected description", errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorDescription_SuccessfulResult_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorDescription("desc", errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorMetadata_ExactMatch_DoesNotThrow()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { ["key"] = "val" };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);

        // Act
        var exception = Record.Exception(() =>
            AssertErrorOr.IsErrorMetadata(new() { ["key"] = "val" }, errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void IsErrorMetadata_SubsetDoesNotMatchExact_ThrowsXunitException()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            ["key1"] = "val1",
            ["key2"] = "val2"
        };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);
        var expected = new Dictionary<string, object> { ["key1"] = "val1" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorMetadata_NoMetadata_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure();
        var expected = new Dictionary<string, object> { ["key"] = "val" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void IsErrorMetadata_SuccessfulResult_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";
        var expected = new Dictionary<string, object> { ["key"] = "val" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.IsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ContainsErrorMetadata_SubsetMatch_DoesNotThrow()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            ["key1"] = "val1",
            ["key2"] = "val2"
        };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);
        var expected = new Dictionary<string, object> { ["key1"] = "val1" };

        // Act
        var exception = Record.Exception(() => AssertErrorOr.ContainsErrorMetadata(expected, errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ContainsErrorMetadata_ExactMatch_DoesNotThrow()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { ["key"] = "val" };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);

        // Act
        var exception = Record.Exception(() =>
            AssertErrorOr.ContainsErrorMetadata(new() { ["key"] = "val" }, errorOr));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ContainsErrorMetadata_KeyMissing_ThrowsXunitException()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { ["key1"] = "val1" };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);
        var expected = new Dictionary<string, object> { ["missing"] = "val" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ContainsErrorMetadata_ValueMismatch_ThrowsXunitException()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { ["key"] = "actual" };
        ErrorOr<string> errorOr = Error.Failure("code", "desc", metadata);
        var expected = new Dictionary<string, object> { ["key"] = "expected" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ContainsErrorMetadata_NoMetadata_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.Failure();
        var expected = new Dictionary<string, object> { ["key"] = "val" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }

    [Fact]
    public void ContainsErrorMetadata_SuccessfulResult_ThrowsXunitException()
    {
        // Arrange
        ErrorOr<string> errorOr = "value";
        var expected = new Dictionary<string, object> { ["key"] = "val" };

        // Act
        var ex = Assert.Throws<XunitException>(() => AssertErrorOr.ContainsErrorMetadata(expected, errorOr));

        // Assert
        output.WriteLine(ex.Message);
    }
}
