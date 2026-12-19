namespace SecureHive.ErrorOr.Xunit.Test;

[TestSubject(typeof(AssertErrorOr))]
public class AssertErrorOrAllocationTest
{
    private const int Iterations = 1_000;

    [Fact]
    public void NotError_SuccessfulResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int> errorOr = 42;
        AssertErrorOr.NotError(errorOr);

        // Act
        var allocated = MeasureAllocations(() =>
        {
            for (var i = 0; i < Iterations; i++)
                AssertErrorOr.NotError(errorOr);
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void IsError_ErrorResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int> errorOr = Error.NotFound();
        AssertErrorOr.IsError(errorOr);

        // Act
        var allocated = MeasureAllocations(() =>
        {
            for (var i = 0; i < Iterations; i++)
                AssertErrorOr.IsError(errorOr);
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void NotError_SuccessfulMultiValueResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int, Guid, long, decimal> errorOr = 42m;
        AssertErrorOr.NotError(errorOr);

        // Act
        var allocated = MeasureAllocations(() =>
        {
            for (var i = 0; i < Iterations; i++)
                AssertErrorOr.NotError(errorOr);
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ThrowIfErrorResult_SuccessfulResult_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int> single = 42;
        ErrorOr<int, Guid> multi = Guid.Empty;
        single.ThrowIfErrorResult();
        multi.ThrowIfErrorResult();

        // Act
        var allocated = MeasureAllocations(() =>
        {
            for (var i = 0; i < Iterations; i++)
            {
                single.ThrowIfErrorResult();
                multi.ThrowIfErrorResult();
            }
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ErrorsEqual_EqualErrorResults_DoesNotAllocate()
    {
        // Arrange
        ErrorOr<int> expected = Error.Conflict("User.Exists");
        ErrorOr<int> actual = Error.Conflict("User.Exists");
        AssertErrorOr.ErrorsEqual(expected, actual);

        // Act
        var allocated = MeasureAllocations(() =>
        {
            for (var i = 0; i < Iterations; i++)
                AssertErrorOr.ErrorsEqual(expected, actual);
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    // The delegate is created once before measuring, so only allocations made by the assertions are counted.
    private static long MeasureAllocations(Action action)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
