namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOr<>))]
public class ErrorOrTest
{
    [Fact]
    public void Success_WithValue_IsErrorIsFalse()
    {
        // Act
        var result = ErrorOr<string>.Success("hello");

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void Success_WithValue_ReturnsValue()
    {
        // Act
        var result = ErrorOr<int>.Success(42);

        // Assert
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Success_NullValue_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() => ErrorOr<string>.Success(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Failure_SingleError_IsErrorIsTrue()
    {
        // Arrange
        var error = Error.NotFound("User.NotFound", "User not found");

        // Act
        var result = ErrorOr<string>.Failure(error);

        // Assert
        Assert.True(result.IsError);
    }

    [Fact]
    public void Failure_SingleError_FirstErrorMatches()
    {
        // Arrange
        var error = Error.Validation("Field.Invalid", "Field is invalid");

        // Act
        var result = ErrorOr<string>.Failure(error);

        // Assert
        Assert.Equal(error, result.FirstError);
    }

    [Fact]
    public void Failure_SingleError_ErrorsContainsSingleEntry()
    {
        // Arrange
        var error = Error.Conflict("Resource.Conflict", "Conflict detected");

        // Act
        var result = ErrorOr<int>.Failure(error);

        // Assert
        Assert.Single(result.Errors);
        Assert.Equal(error, result.Errors[0]);
    }

    [Fact]
    public void Failure_MultipleErrors_ErrorsContainsAll()
    {
        // Arrange
        var errors = new[]
        {
            Error.Validation("Field1.Invalid", "Field1 is invalid"), Error.Validation("Field2.Invalid", "Field2 is invalid"),
        };

        // Act
        var result = ErrorOr<string>.Failure(errors);

        // Assert
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(errors[0], result.Errors[0]);
        Assert.Equal(errors[1], result.Errors[1]);
    }

    [Fact]
    public void Failure_EmptyErrorsArray_ThrowsArgumentException()
    {
        // Act
        var exception = Record.Exception(() => ErrorOr<string>.Failure([]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public void Failure_NullErrorsArray_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() => ErrorOr<string>.Failure(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Value_OnErrorResult_ThrowsInvalidOperationException()
    {
        // Arrange
        var result = ErrorOr<string>.Failure(Error.Unexpected("Err", "Unexpected"));

        // Act
        var exception = Record.Exception(() => result.Value);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void Errors_OnSuccessResult_ThrowsInvalidOperationException()
    {
        // Arrange
        var result = ErrorOr<string>.Success("ok");

        // Act
        var exception = Record.Exception(() => result.Errors);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void FirstError_OnSuccessResult_ThrowsInvalidOperationException()
    {
        // Arrange
        var result = ErrorOr<int>.Success(1);

        // Act
        var exception = Record.Exception(() => result.FirstError);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void FirstError_MultipleErrors_ReturnsFirst()
    {
        // Arrange
        var first = Error.Validation("First", "First error");
        var second = Error.Validation("Second", "Second error");
        var result = ErrorOr<string>.Failure([first, second]);

        // Act
        var firstError = result.FirstError;

        // Assert
        Assert.Equal(first, firstError);
    }

    [Fact]
    public void ImplicitConversion_FromValue_CreatesSuccessResult()
    {
        // Act
        ErrorOr<string> result = "hello";

        // Assert
        Assert.False(result.IsError);
        Assert.Equal("hello", result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromError_CreatesErrorResult()
    {
        // Arrange
        var error = Error.NotFound("Item.NotFound", "Not found");

        // Act
        ErrorOr<string> result = error;

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(error, result.FirstError);
    }

    [Fact]
    public void ImplicitConversion_FromErrorList_CreatesErrorResult()
    {
        // Arrange
        var errors = new List<Error>
        {
            Error.Validation("A", "A desc"),
            Error.Validation("B", "B desc"),
        };

        // Act
        ErrorOr<int> result = errors;

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void ImplicitConversion_FromNullErrorList_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            ErrorOr<int> _ = (List<Error>)null!;
        });

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void ImplicitConversion_FromEmptyErrorList_ThrowsArgumentException()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            ErrorOr<int> _ = new List<Error>();
        });

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public void ImplicitConversion_FromErrorArray_CreatesErrorResult()
    {
        // Arrange
        Error[] errors = [Error.Failure("X", "X desc")];

        // Act
        ErrorOr<string> result = errors;

        // Assert
        Assert.True(result.IsError);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void ImplicitConversion_FromNullErrorArray_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() =>
            {
                ErrorOr<string> _ = (Error[])null!;
            }
        );

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Equals_TwoSuccessWithSameValue_ReturnsTrue()
    {
        // Arrange
        var a = ErrorOr<int>.Success(42);
        var b = ErrorOr<int>.Success(42);

        // Act
        var areEqual = a.Equals(b);

        // Assert
        Assert.True(areEqual);
    }

    [Fact]
    public void Equals_TwoSuccessWithDifferentValues_ReturnsFalse()
    {
        // Arrange
        var a = ErrorOr<int>.Success(1);
        var b = ErrorOr<int>.Success(2);

        // Act
        var areEqual = a.Equals(b);

        // Assert
        Assert.False(areEqual);
    }

    [Fact]
    public void Equals_SuccessAndError_ReturnsFalse()
    {
        // Arrange
        var success = ErrorOr<string>.Success("ok");
        var failure = ErrorOr<string>.Failure(Error.Unexpected("Err", "desc"));

        // Act
        var areEqual = success.Equals(failure);

        // Assert
        Assert.False(areEqual);
    }

    [Fact]
    public void Equals_TwoErrorsWithSameErrors_ReturnsTrue()
    {
        // Arrange
        var error = Error.NotFound("Code", "Desc");
        var a = ErrorOr<string>.Failure(error);
        var b = ErrorOr<string>.Failure(error);

        // Act
        var areEqual = a.Equals(b);

        // Assert
        Assert.True(areEqual);
    }

    [Fact]
    public void Equals_TwoErrorsWithDifferentErrors_ReturnsFalse()
    {
        // Arrange
        var a = ErrorOr<string>.Failure(Error.NotFound("A", "A"));
        var b = ErrorOr<string>.Failure(Error.NotFound("B", "B"));

        // Act
        var areEqual = a.Equals(b);

        // Assert
        Assert.False(areEqual);
    }

    [Fact]
    public void Equals_TwoErrorsWithDifferentCount_ReturnsFalse()
    {
        // Arrange
        var a = ErrorOr<string>.Failure([Error.NotFound("A", "A")]);
        var b = ErrorOr<string>.Failure([Error.NotFound("A", "A"), Error.NotFound("B", "B")]);

        // Act
        var areEqual = a.Equals(b);

        // Assert
        Assert.False(areEqual);
    }

    [Fact]
    public void GetHashCode_TwoEqualSuccessResults_SameHashCode()
    {
        // Arrange
        var a = ErrorOr<int>.Success(42);
        var b = ErrorOr<int>.Success(42);

        // Act
        var aHashCode = a.GetHashCode();
        var bHashCode = b.GetHashCode();

        // Assert
        Assert.Equal(aHashCode, bHashCode);
    }

    [Fact]
    public void GetHashCode_TwoEqualErrorResults_SameHashCode()
    {
        // Arrange
        var error = Error.Validation("Code", "Desc");
        var a = ErrorOr<int>.Failure(error);
        var b = ErrorOr<int>.Failure(error);

        // Act
        var aHashCode = a.GetHashCode();
        var bHashCode = b.GetHashCode();

        // Assert
        Assert.Equal(aHashCode, bHashCode);
    }

    [Fact]
    public void Match_SuccessResult_ExecutesOnValue()
    {
        // Arrange
        var result = ErrorOr<int>.Success(10);

        // Act
        var output = result.Match(
            onValue: v => v * 2,
            onError: _ => -1
        );

        // Assert
        Assert.Equal(20, output);
    }

    [Fact]
    public void Match_ErrorResult_ExecutesOnError()
    {
        // Arrange
        var error = Error.Failure("Err", "Something failed");
        var result = ErrorOr<int>.Failure(error);

        // Act
        var output = result.Match(
            onValue: v => v * 2,
            onError: errors => errors.Count
        );

        // Assert
        Assert.Equal(1, output);
    }

    [Fact]
    public void Match_ErrorResultWithMultipleErrors_PassesAllErrors()
    {
        // Arrange
        var result = ErrorOr<string>.Failure(
            [
                Error.Validation("A", "A"), Error.Validation("B", "B"),
                Error.Validation("C", "C"),
            ]
        );

        // Act
        var count = result.Match(
            onValue: _ => 0,
            onError: errors => errors.Count
        );

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public void ThrowIfError_SuccessResult_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> result = "ok";

        // Act
        var exception = Record.Exception(result.ThrowIfError);

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ThrowIfError_ErrorResult_ThrowsErrorOrException()
    {
        // Arrange
        var error = Error.Validation("Name.Required", "Name is required.");
        ErrorOr<string> result = error;

        // Act
        var exception = Assert.Throws<ErrorOrException>(result.ThrowIfError);

        // Assert
        Assert.Same(result.Errors, exception.Errors);
        Assert.Contains("ErrorOr contained errors (Count: 1):", exception.Message);
        Assert.Contains("[Validation] Name.Required: Name is required.", exception.Message);
        Assert.Contains($"at {error.Origin}", exception.Message);
    }

    [Fact]
    public void ThrowIfError_MultipleErrors_ThrowsErrorOrExceptionWithAllErrors()
    {
        // Arrange
        Error[] errors =
        [
            Error.Validation("Name.Required", "Name is required."),
            Error.NotFound("User.NotFound", "User was not found."),
        ];
        var result = ErrorOr<string>.Failure(errors);

        // Act
        var exception = Assert.Throws<ErrorOrException>(result.ThrowIfError);

        // Assert
        Assert.Same(result.Errors, exception.Errors);
        Assert.Equal(2, exception.Errors.Count);
        Assert.Equal(errors[0], exception.Errors[0]);
        Assert.Equal(errors[1], exception.Errors[1]);
        Assert.Contains("ErrorOr contained errors (Count: 2):", exception.Message);
        Assert.Contains("[Validation] Name.Required: Name is required.", exception.Message);
        Assert.Contains("[NotFound] User.NotFound: User was not found.", exception.Message);
        Assert.Contains($"at {errors[0].Origin}", exception.Message);
        Assert.Contains($"at {errors[1].Origin}", exception.Message);
    }

    [Fact]
    public void ThrowOnlyInDebug_SuccessResult_DoesNotThrow()
    {
        // Arrange
        ErrorOr<string> result = "ok";

        // Act
        var exception = Record.Exception(() => result.ThrowOnlyInDebug());

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ThrowOnlyInDebug_ErrorResult_UsesDebugConditionalBehavior()
    {
        // Arrange
        ErrorOr<string> result = Error.Failure("Debug.Failure", "Debug failure.");

        // Act
        var exception = Record.Exception(() => result.ThrowOnlyInDebug());

        // Assert
#if DEBUG
        var errorOrException = Assert.IsType<ErrorOrException>(exception);
        Assert.Same(result.Errors, errorOrException.Errors);
        Assert.Contains($"at {result.FirstError.Origin}", errorOrException.Message);
#else
        Assert.Null(exception);
#endif
    }

    [Fact]
    public void ImplicitConversion_SuccessResult_CreatesSuccessErrorOr()
    {
        // Act
        ErrorOr<Success> result = Result.Success;

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void ImplicitConversion_CreatedResult_CreatesSuccessErrorOr()
    {
        // Act
        ErrorOr<Created> result = Result.Created;

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void ImplicitConversion_DeletedResult_CreatesSuccessErrorOr()
    {
        // Act
        ErrorOr<Deleted> result = Result.Deleted;

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void ImplicitConversion_UpdatedResult_CreatesSuccessErrorOr()
    {
        // Act
        ErrorOr<Updated> result = Result.Updated;

        // Assert
        Assert.False(result.IsError);
    }
}
