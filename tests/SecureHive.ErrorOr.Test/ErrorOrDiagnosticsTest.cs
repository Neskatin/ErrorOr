using System.Diagnostics;

namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(ErrorOr<>))]
public class ErrorOrDiagnosticsTest
{
    [Fact]
    public void AddToActivity_MultipleErrors_AddsOriginsToEventsAndTags()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        Error[] errors =
        [
            Error.NotFound("User.NotFound", filePath: "Users.cs", lineNumber: 12, memberName: "GetUser"),
            Error.Validation("Name.Invalid", filePath: "Names.cs", lineNumber: 34, memberName: "Validate"),
        ];
        var result = ErrorOr<string>.Failure(errors);

        // Act
        result.AddToActivity();

        // Assert
        var events = activity.Events.ToArray();
        Assert.Equal(errors.Length, events.Length);
        for (var i = 0; i < errors.Length; i++)
        {
            Assert.Equal($"{errors[i]} at {errors[i].Origin}", events[i].Name);
            var tags = events[i].Tags.ToDictionary();
            Assert.Equal(errors[i].Origin.FilePath, tags["error.origin.file"]);
            Assert.Equal(errors[i].Origin.LineNumber, tags["error.origin.line"]);
            Assert.Equal(errors[i].Origin.MemberName, tags["error.origin.member"]);
        }
    }

    [Fact]
    public void FailIfError_ErrorResult_IncludesOriginInStatusAndEvent()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        var error = Error.Failure(filePath: "Orders.cs", lineNumber: 56, memberName: "SaveOrder");
        ErrorOr<string> result = error;

        // Act
        result.FailIfError();

        // Assert
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
        Assert.Equal($"{error} at {error.Origin}", activity.StatusDescription);
        Assert.Equal($"{error} at {error.Origin}", Assert.Single(activity.Events).Name);
    }

    [Fact]
    public void AddToActivity_SuccessResult_DoesNotAddEvents()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        ErrorOr<string> result = "ok";

        // Act
        result.AddToActivity();
        result.FailIfError();

        // Assert
        Assert.Empty(activity.Events);
        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
    }

    [Fact]
    public void AddToActivity_NoCurrentActivity_DoesNotThrow()
    {
        // Arrange
        var previousActivity = Activity.Current;
        Activity.Current = null;
        ErrorOr<string> result = Error.Failure();

        try
        {
            // Act
            var exception = Record.Exception(result.AddToActivity);

            // Assert
            Assert.Null(exception);
        }
        finally
        {
            Activity.Current = previousActivity;
        }
    }

    [Fact]
    public void AddToActivity_DefaultError_OmitsUnavailableOrigin()
    {
        // Arrange
        using var activity = new Activity("test").Start();
        var error = default(Error);
        ErrorOr<string> result = error;

        // Act
        result.AddToActivity();

        // Assert
        var activityEvent = Assert.Single(activity.Events);
        Assert.Equal(error.ToString(), activityEvent.Name);
        Assert.Empty(activityEvent.Tags);
    }

    [Fact]
    public void Value_ErrorResult_IncludesAllErrorOriginsInException()
    {
        // Arrange
        Error[] errors =
        [
            Error.Failure(filePath: "First.cs", lineNumber: 10, memberName: "First"),
            Error.NotFound(filePath: "Second.cs", lineNumber: 20, memberName: "Second"),
        ];
        var result = ErrorOr<string>.Failure(errors);

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => result.Value);

        // Assert
        Assert.Contains("The Value property cannot be accessed", exception.Message);
        Assert.All(errors, error => Assert.Contains($"{error} at {error.Origin}", exception.Message));
    }

    [Fact]
    public void ThrowIfError_DefaultError_OmitsUnavailableOrigin()
    {
        // Arrange
        ErrorOr<string> result = default(Error);

        // Act
        var exception = Assert.Throws<ErrorOrException>(result.ThrowIfError);

        // Assert
        Assert.Contains(default(Error).ToString(), exception.Message);
        Assert.DoesNotContain(" at ", exception.Message);
    }
}
