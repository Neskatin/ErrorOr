using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOr<,>))]
public class ErrorOrMultiValueTest
{
    [Fact]
    public void Switch_FirstValue_MatchesFirstCase()
    {
        // Arrange
        ErrorOr<int, string> result = 42;

        // Act
        var matched = Describe(result);

        // Assert
        Assert.Equal("int 42", matched);
    }

    [Fact]
    public void Switch_SecondValue_MatchesSecondCase()
    {
        // Arrange
        ErrorOr<int, string> result = "hello";

        // Act
        var matched = Describe(result);

        // Assert
        Assert.Equal("string hello", matched);
    }

    [Fact]
    public void Switch_ErrorResult_MatchesErrorCase()
    {
        // Arrange
        ErrorOr<int, string> result = Error.NotFound("User.NotFound");

        // Act
        var matched = Describe(result);

        // Assert
        Assert.Equal("error User.NotFound", matched);
    }

    [Fact]
    public void Switch_DefaultResult_MatchesNullCase()
    {
        // Arrange
        var result = default(ErrorOr<int, string>);

        // Act
        var matched = Describe(result);

        // Assert
        Assert.Equal("default", matched);
    }

    [Fact]
    public void Switch_ValueTypeResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int, Guid> result = Guid.NewGuid();
        MatchValueTypes(result);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
            MatchValueTypes(result);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Success_NullValue_ThrowsArgumentNullException()
    {
        // Act
        var exception = Record.Exception(() => ErrorOr<int, string>.Success((string)null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Failure_EmptyErrors_ThrowsArgumentException()
    {
        // Act
        var exception = Record.Exception(() => ErrorOr<int, string>.Failure([]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public void Failure_MultipleErrors_ErrorsContainsAll()
    {
        // Arrange
        Error[] errors = [Error.Validation("Name.Invalid"), Error.Conflict("Name.Taken")];

        // Act
        var result = ErrorOr<int, string>.Failure(errors);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(errors, result.Errors);
        Assert.Equal(errors[0], result.FirstError);
    }

    [Fact]
    public void ImplicitConversion_ListOfErrors_CreatesErrorResult()
    {
        // Arrange
        var errors = new List<Error> { Error.Validation(), Error.Unexpected() };

        // Act
        ErrorOr<int, string> result = errors;

        // Assert
        Assert.Equal(errors, result.Errors);
    }

    [Fact]
    public void IsError_SuccessResult_ReturnsFalse()
    {
        // Arrange
        ErrorOr<int, string> result = "ok";

        // Act
        var isError = result.IsError;

        // Assert
        Assert.False(isError);
    }

    [Fact]
    public void Errors_SuccessResult_ThrowsInvalidOperationException()
    {
        // Arrange
        ErrorOr<int, string> result = 1;

        // Act
        var exception = Record.Exception(() => result.Errors);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void FirstError_SuccessResult_ThrowsInvalidOperationException()
    {
        // Arrange
        ErrorOr<int, string> result = 1;

        // Act
        var exception = Record.Exception(() => result.FirstError);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void Match_SecondValue_InvokesSecondHandler()
    {
        // Arrange
        ErrorOr<int, string> result = "hello";

        // Act
        var matched = result.Match(
            value => $"int {value}",
            value => $"string {value}",
            errors => $"error {errors[0].Code}");

        // Assert
        Assert.Equal("string hello", matched);
    }

    [Fact]
    public void Match_ErrorResult_InvokesErrorHandler()
    {
        // Arrange
        ErrorOr<int, string> result = Error.Conflict("User.Exists");

        // Act
        var matched = result.Match(
            value => $"int {value}",
            value => $"string {value}",
            errors => $"error {errors[0].Code}");

        // Assert
        Assert.Equal("error User.Exists", matched);
    }

    [Fact]
    public void Match_DefaultResult_ThrowsInvalidOperationException()
    {
        // Arrange
        var result = default(ErrorOr<int, string>);

        // Act
        var exception = Record.Exception(() => result.Match(_ => 1, _ => 2, _ => 3));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void Equals_SameCaseAndValue_ReturnsTrue()
    {
        // Arrange
        ErrorOr<int, string> first = "hello";
        ErrorOr<int, string> second = "hello";

        // Act
        var equal = first == second;

        // Assert
        Assert.True(equal);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_SameValueInDifferentCase_ReturnsFalse()
    {
        // Arrange
        var first = ErrorOr<int, long>.Success(1);
        var second = ErrorOr<int, long>.Success(1L);

        // Act
        var equal = first == second;

        // Assert
        Assert.False(equal);
    }

    [Fact]
    public void Equals_EqualErrors_ReturnsTrue()
    {
        // Arrange
        ErrorOr<int, string> first = Error.NotFound("User.NotFound");
        ErrorOr<int, string> second = Error.NotFound("User.NotFound");

        // Act
        var equal = first == second;

        // Assert
        Assert.True(equal);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_DefaultAndError_ReturnsFalse()
    {
        // Arrange
        var first = default(ErrorOr<int, string>);
        ErrorOr<int, string> second = Error.Unexpected();

        // Act
        var equal = first == second;

        // Assert
        Assert.False(equal);
    }

    [Fact]
    public void ToString_DefaultResult_DoesNotThrow()
    {
        // Arrange
        var result = default(ErrorOr<int, string>);

        // Act
        var text = result.ToString();

        // Assert
        Assert.Equal("ErrorOr { }", text);
    }

    [Fact]
    public void ToString_SecondValue_ReturnsValue()
    {
        // Arrange
        ErrorOr<int, string> result = "hello";

        // Act
        var text = result.ToString();

        // Assert
        Assert.Equal("ErrorOr { Value = hello }", text);
    }

    [Fact]
    public void ThrowIfError_ErrorResult_ThrowsErrorOrException()
    {
        // Arrange
        ErrorOr<int, string> result = Error.Validation("Name.Required");

        // Act
        var exception = Record.Exception(result.ThrowIfError);

        // Assert
        var errorOrException = Assert.IsType<ErrorOrException>(exception);
        Assert.Equal(result.Errors, errorOrException.Errors);
    }

    [Fact]
    public void ThrowIfError_SuccessResult_DoesNotThrow()
    {
        // Arrange
        ErrorOr<int, string> result = 1;

        // Act
        var exception = Record.Exception(result.ThrowIfError);

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void FailIfError_ErrorResult_SetsActivityStatus()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        ErrorOr<int, string> result = Error.Failure("Order.Failed");

        // Act
        result.FailIfError();

        // Assert
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
        Assert.Single(activity.Events);
    }

    [Fact]
    public void AddToActivity_SuccessResult_DoesNotAddEvents()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        ErrorOr<int, string> result = "ok";

        // Act
        result.AddToActivity();

        // Assert
        Assert.Empty(activity.Events);
    }

    [Theory]
    [InlineData(1, "T1")]
    [InlineData(2, "T2")]
    [InlineData(3, "T3")]
    [InlineData(0, "error")]
    public void Switch_ThreeValueResult_MatchesCase(int caseNumber, string expected)
    {
        // Arrange
        ErrorOr<int, string, Guid> result = caseNumber switch
        {
            1 => 1,
            2 => "two",
            3 => Guid.Empty,
            _ => Error.Unexpected(),
        };

        // Act
        var matched = result switch
        {
            int => "T1",
            string => "T2",
            Guid => "T3",
            IReadOnlyList<Error> => "error",
            _ => throw new ArgumentOutOfRangeException()
        };

        // Assert
        Assert.Equal(expected, matched);
    }

    [Theory]
    [InlineData(1, "T1")]
    [InlineData(2, "T2")]
    [InlineData(3, "T3")]
    [InlineData(4, "T4")]
    [InlineData(0, "error")]
    public void Switch_FourValueResult_MatchesCase(int caseNumber, string expected)
    {
        // Arrange
        ErrorOr<int, string, Guid, Success> result = caseNumber switch
        {
            1 => 1,
            2 => "two",
            3 => Guid.Empty,
            4 => Result.Success,
            _ => Error.Unexpected(),
        };

        // Act
        var matched = result switch
        {
            int => "T1",
            string => "T2",
            Guid => "T3",
            Success => "T4",
            IReadOnlyList<Error> => "error",
            _ => throw new ArgumentOutOfRangeException()
        };

        // Assert
        Assert.Equal(expected, matched);
    }

    [Fact]
    public void Match_FourValueResult_InvokesMatchingHandler()
    {
        // Arrange
        ErrorOr<int, string, Guid, Success> result = Result.Success;

        // Act
        var matched = result.Match(
            _ => "T1",
            _ => "T2",
            _ => "T3",
            _ => "T4",
            _ => "error");

        // Assert
        Assert.Equal("T4", matched);
    }

    [Fact]
    public void Equals_FourValueSameCaseAndValue_ReturnsTrue()
    {
        // Arrange
        var id = Guid.NewGuid();
        ErrorOr<int, string, Guid, Success> first = id;
        ErrorOr<int, string, Guid, Success> second = id;

        // Act
        var equal = first == second;

        // Assert
        Assert.True(equal);
    }

    [Fact]
    public void Switch_FourValueValueTypeResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int, long, Guid, Success> result = Result.Success;
        MatchFourValueTypes(result);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
            MatchFourValueTypes(result);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    private static string Describe(ErrorOr<int, string> result) =>
        result switch
        {
            int value => $"int {value}",
            string value => $"string {value}",
            IReadOnlyList<Error> errors => $"error {errors[0].Code}",
            null => "default",
        };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchValueTypes(ErrorOr<int, Guid> result) =>
        result switch
        {
            int value => value,
            Guid => 1,
            IReadOnlyList<Error> errors => errors.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
        };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int MatchFourValueTypes(ErrorOr<int, long, Guid, Success> result) =>
        result switch
        {
            int value => value,
            long => 2,
            Guid => 3,
            Success => 4,
            IReadOnlyList<Error> errors => errors.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
        };
}
