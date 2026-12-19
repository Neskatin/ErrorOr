using System.Runtime.CompilerServices;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOr<>))]
public class ErrorOrUnionTest
{
    [Fact]
    public void Switch_SuccessResult_MatchesValueCase()
    {
        // Arrange
        ErrorOr<string> result = "hello";

        // Act
        var matched = result switch
        {
            string value => value,
            IReadOnlyList<Error> errors => errors[0].Code,
            _ => throw new ArgumentOutOfRangeException()
        };

        // Assert
        Assert.Equal("hello", matched);
    }

    [Fact]
    public void Switch_ErrorResult_MatchesErrorCase()
    {
        // Arrange
        ErrorOr<string> result = Error.NotFound("User.NotFound");

        // Act
        var matched = result switch
        {
            string value => value,
            IReadOnlyList<Error> errors => errors[0].Code,
            _ => throw new ArgumentOutOfRangeException()
        };

        // Assert
        Assert.Equal("User.NotFound", matched);
    }

    [Fact]
    public void Switch_DefaultReferenceTypeResult_MatchesNullCase()
    {
        // Arrange
        var result = default(ErrorOr<string>);

        // Act
        var matched = result switch
        {
            string => "value",
            IReadOnlyList<Error> => "errors",
            null => "default",
        };

        // Assert
        Assert.Equal("default", matched);
    }

    [Fact]
    public void Switch_DefaultValueTypeResult_MatchesValueCase()
    {
        // Arrange
        var result = default(ErrorOr<int>);

        // Act
        var matched = result switch
        {
            int value => value,
            IReadOnlyList<Error> => -1,
            _ => throw new ArgumentOutOfRangeException()
        };

        // Assert
        Assert.Equal(0, matched);
    }

    [Fact]
    public void Switch_ValueTypeResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int> result = 42;
        MatchValueType(result);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
            MatchValueType(result);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Switch_MarkerResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<Success> result = Result.Success;
        MatchMarker(result);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
            MatchMarker(result);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ImplicitConversion_ReadOnlyListOfErrors_CreatesErrorResult()
    {
        // Arrange
        IReadOnlyList<Error> errors = new List<Error>
        {
            Error.Conflict(),
            Error.Validation()
        };

        // Act
        ErrorOr<string> result = errors;

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(errors, result.Errors);
    }

    [Fact]
    public void ImplicitConversion_EmptyReadOnlyListOfErrors_ThrowsArgumentException()
    {
        // Arrange
        IReadOnlyList<Error> errors = new List<Error>();

        // Act
        var exception = Record.Exception(() =>
            {
                ErrorOr<string> result = errors;

                return result;
            }
        );

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public void ToString_SuccessResult_ReturnsValue()
    {
        // Arrange
        ErrorOr<int> result = 42;

        // Act
        var text = result.ToString();

        // Assert
        Assert.Equal("ErrorOr { Value = 42 }", text);
    }

    [Fact]
    public void ToString_ErrorResult_ReturnsErrors()
    {
        // Arrange
        ErrorOr<int> result = Error.NotFound("User.NotFound", "User was not found.");

        // Act
        var text = result.ToString();

        // Assert
        Assert.Equal("ErrorOr { Errors = [[NotFound] User.NotFound: User was not found.] }", text);
    }

    [Fact]
    public void GetHashCode_DefaultReferenceTypeResult_DoesNotThrow()
    {
        // Arrange
        var result = default(ErrorOr<string>);

        // Act
        var exception = Record.Exception(() => result.GetHashCode());

        // Assert
        Assert.Null(exception);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchValueType(ErrorOr<int> result) =>
        result switch
        {
            int value => value,
            IReadOnlyList<Error> errors => errors.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
        };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchMarker(ErrorOr<Success> result) =>
        result switch
        {
            Success => 1,
            IReadOnlyList<Error> errors => errors.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
        };
}
