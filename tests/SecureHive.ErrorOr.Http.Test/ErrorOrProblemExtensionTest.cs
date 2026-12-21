using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace SecureHive.ErrorOr.Http.Test;

[TestSubject(typeof(ErrorOrProblemExtension))]
public class ErrorOrProblemExtensionTest
{
    [Fact]
    public void HandleSuccess_SuccessType_ReturnsOk()
    {
        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(Result.Success);

        // Assert
        Assert.IsType<Ok>(result);
    }

    [Fact]
    public void HandleSuccess_CreatedType_ReturnsCreated()
    {
        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(Result.Created);

        // Assert
        Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Created>(result);
    }

    [Fact]
    public void HandleSuccess_DeletedType_ReturnsNoContent()
    {
        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(Result.Deleted);

        // Assert
        Assert.IsType<NoContent>(result);
    }

    [Fact]
    public void HandleSuccess_UpdatedType_ReturnsOk()
    {
        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(Result.Updated);

        // Assert
        Assert.IsType<Ok>(result);
    }

    [Fact]
    public void HandleSuccess_ArbitraryValue_ReturnsOkWithValue()
    {
        // Arrange
        var value = "test-value";

        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(value);

        // Assert
        var okResult = Assert.IsType<Ok<string>>(result);
        Assert.Equal("test-value", okResult.Value);
    }

    [Fact]
    public void HandleSuccess_IntValue_ReturnsOkWithValue()
    {
        // Arrange
        var value = 42;

        // Act
        var result = ErrorOrProblemExtension.HandleSuccess(value);

        // Assert
        var okResult = Assert.IsType<Ok<int>>(result);
        Assert.Equal(42, okResult.Value);
    }

    [Fact]
    public void HandleFailure_ValidationError_Returns400()
    {
        // Arrange
        var error = Error.Validation("Validation.Failed", "A field is invalid");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_NotFoundError_Returns404()
    {
        // Arrange
        var error = Error.NotFound("Entity.NotFound", "Entity was not found");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_ConflictError_Returns409()
    {
        // Arrange
        var error = Error.Conflict("Entity.Conflict", "Entity already exists");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_UnauthorizedError_Returns401()
    {
        // Arrange
        var error = Error.Unauthorized("Auth.Unauthorized", "Not authenticated");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_ForbiddenError_Returns403()
    {
        // Arrange
        var error = Error.Forbidden("Auth.Forbidden", "Access denied");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_FailureError_Returns412()
    {
        // Arrange
        var error = Error.Failure("General.Failure", "Something failed");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status412PreconditionFailed, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_UnexpectedError_Returns500()
    {
        // Arrange
        var error = Error.Unexpected("General.Unexpected", "An unexpected error occurred");

        // Act
        var result = error.HandleFailure();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemResult.StatusCode);
    }

    [Fact]
    public void HandleFailure_ErrorList_SetsTitleToFirstErrorCode()
    {
        // Arrange
        var errors = new List<Error>
        {
            Error.Validation("Field.Invalid", "The field is invalid"),
            Error.Validation("Field.TooLong", "The field is too long"),
        };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal("Field.Invalid", problemResult.ProblemDetails.Title);
    }

    [Fact]
    public void HandleFailure_ErrorList_SetsDetailToFirstErrorDescription()
    {
        // Arrange
        var errors = new List<Error>
        {
            Error.Validation("Field.Invalid", "The field is invalid"),
        };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal("The field is invalid", problemResult.ProblemDetails.Detail);
    }

    [Fact]
    public void HandleFailure_ErrorList_SetsTypeToErrorTypeName()
    {
        // Arrange
        var errors = new List<Error> { Error.NotFound("Entity.NotFound", "Not found") };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal("NotFound", problemResult.ProblemDetails.Type);
    }

    [Fact]
    public void HandleFailure_ErrorList_IncludesErrorCodeExtension()
    {
        // Arrange
        var errors = new List<Error> { Error.Conflict("Dup.Conflict", "Duplicate") };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal("Dup.Conflict", problemResult.ProblemDetails.Extensions["errorCode"]);
    }

    [Fact]
    public void HandleFailure_ErrorList_IncludesAllErrorsInExtension()
    {
        // Arrange
        var errors = new List<Error>
        {
            Error.Validation("Field.Invalid", "Invalid"),
            Error.Validation("Field.Required", "Required"),
        };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        var extensionErrors = Assert.IsAssignableFrom<IReadOnlyList<Error>>(
            problemResult.ProblemDetails.Extensions["errors"]
        );
        Assert.Equal(2, extensionErrors.Count);
    }

    [Fact]
    public void HandleFailure_ErrorList_IncludesTraceIdExtension()
    {
        // Arrange
        var errors = new List<Error> { Error.Failure("Fail", "Failure") };

        // Act
        var result = ErrorOrProblemExtension.HandleFailure(errors);

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.True(problemResult.ProblemDetails.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public void HandleFailure_ActivityErrorLoggingEnabled_AddsFormattedErrorsToCurrentActivity()
    {
        // Arrange
        var previousEnabled = ErrorOrOptions.ActivityErrorLoggingEnabled;
        var previousPropertyName = ErrorOrOptions.ActivityErrorsPropertyName;
        ErrorOrOptions.ActivityErrorLoggingEnabled = true;
        ErrorOrOptions.ActivityErrorsPropertyName = "errorOr.test.errors";
        using var activity = new Activity("test").Start();
        var errors = new List<Error>
        {
            Error.Validation("Field.Invalid", "Invalid"),
            Error.Conflict("Field.Conflict", "Conflict"),
        };

        try
        {
            // Act
            _ = ErrorOrProblemExtension.HandleFailure(errors);

            // Assert
            Assert.Equal(
                $"[Validation] Field.Invalid: Invalid at {errors[0].Origin}{Environment.NewLine}[Conflict] Field.Conflict: Conflict at {errors[1].Origin}",
                activity.GetTagItem("errorOr.test.errors")
            );
        }
        finally
        {
            ErrorOrOptions.ActivityErrorLoggingEnabled = previousEnabled;
            ErrorOrOptions.ActivityErrorsPropertyName = previousPropertyName;
        }
    }

    [Fact]
    public void HandleFailure_ActivityErrorLoggingDisabled_DoesNotAddErrorsToCurrentActivity()
    {
        // Arrange
        var previousEnabled = ErrorOrOptions.ActivityErrorLoggingEnabled;
        var previousPropertyName = ErrorOrOptions.ActivityErrorsPropertyName;
        ErrorOrOptions.ActivityErrorLoggingEnabled = false;
        ErrorOrOptions.ActivityErrorsPropertyName = "errorOr.disabled.errors";
        using var activity = new Activity("test").Start();

        try
        {
            // Act
            _ = Error.Failure("Fail", "Failure").HandleFailure();

            // Assert
            Assert.Null(activity.GetTagItem("errorOr.disabled.errors"));
        }
        finally
        {
            ErrorOrOptions.ActivityErrorLoggingEnabled = previousEnabled;
            ErrorOrOptions.ActivityErrorsPropertyName = previousPropertyName;
        }
    }

    [Fact]
    public void ActivityErrorsPropertyName_NullOrWhiteSpace_ThrowsArgumentException()
    {
        // Arrange
        var previousPropertyName = ErrorOrOptions.ActivityErrorsPropertyName;

        try
        {
            // Act
            var exception = Record.Exception(() => ErrorOrOptions.ActivityErrorsPropertyName = " ");

            // Assert
            Assert.IsType<ArgumentException>(exception);
        }
        finally
        {
            ErrorOrOptions.ActivityErrorsPropertyName = previousPropertyName;
        }
    }

    [Fact]
    public void MatchResponse_SuccessWithoutHandler_ReturnsOk()
    {
        // Arrange
        ErrorOr<string> errorOr = "hello";

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        var okResult = Assert.IsType<Ok<string>>(result);
        Assert.Equal("hello", okResult.Value);
    }

    [Fact]
    public void MatchResponse_SuccessWithCustomHandler_UsesCustomHandler()
    {
        // Arrange
        ErrorOr<string> errorOr = "hello";

        // Act
        var result = errorOr.MatchResponse(value => TypedResults.Accepted(null as string, value));

        // Assert
        Assert.IsType<Accepted<string>>(result);
    }

    [Fact]
    public void MatchResponse_Error_ReturnsProblem()
    {
        // Arrange
        ErrorOr<string> errorOr = Error.NotFound("Item.NotFound", "Item not found");

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, problemResult.StatusCode);
    }

    [Fact]
    public void MatchResponse_SuccessResult_ReturnsOkWithNoBody()
    {
        // Arrange
        ErrorOr<Success> errorOr = Result.Success;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<Ok>(result);
    }

    [Fact]
    public void MatchResponse_CreatedResult_ReturnsCreated()
    {
        // Arrange
        ErrorOr<Created> errorOr = Result.Created;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Created>(result);
    }

    [Fact]
    public void MatchResponse_DeletedResult_ReturnsNoContent()
    {
        // Arrange
        ErrorOr<Deleted> errorOr = Result.Deleted;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<NoContent>(result);
    }

    [Fact]
    public void MatchResponse_UpdatedResult_ReturnsOk()
    {
        // Arrange
        ErrorOr<Updated> errorOr = Result.Updated;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<Ok>(result);
    }

    [Fact]
    public async Task MatchResponse_AsyncSuccess_ReturnsOk()
    {
        // Arrange
        var errorOrTask = Task.FromResult<ErrorOr<string>>("async-value");

        // Act
        var result = await errorOrTask.MatchResponse();

        // Assert
        var okResult = Assert.IsType<Ok<string>>(result);
        Assert.Equal("async-value", okResult.Value);
    }

    [Fact]
    public async Task MatchResponse_AsyncError_ReturnsProblem()
    {
        // Arrange
        var errorOrTask =
            Task.FromResult<ErrorOr<string>>(Error.Unauthorized("Auth.Fail", "Unauthorized"));

        // Act
        var result = await errorOrTask.MatchResponse();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problemResult.StatusCode);
    }

    [Fact]
    public async Task MatchResponse_AsyncSuccessWithCustomHandler_UsesCustomHandler()
    {
        // Arrange
        var errorOrTask = Task.FromResult<ErrorOr<int>>(99);

        // Act
        var result = await errorOrTask.MatchResponse(v => TypedResults.Ok(v * 2));

        // Assert
        var okResult = Assert.IsType<Ok<int>>(result);
        Assert.Equal(198, okResult.Value);
    }

    [Fact]
    public void MatchResponse_TwoValueFirstCase_MapsFirstCase()
    {
        // Arrange
        ErrorOr<Created, Updated> errorOr = Result.Created;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Created>(result);
    }

    [Fact]
    public void MatchResponse_TwoValueSecondCase_MapsSecondCase()
    {
        // Arrange
        ErrorOr<Created, Updated> errorOr = Result.Updated;

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        Assert.IsType<Ok>(result);
    }

    [Fact]
    public void MatchResponse_TwoValueError_ReturnsProblem()
    {
        // Arrange
        ErrorOr<Created, Updated> errorOr = Error.Conflict("Item.Exists", "Item exists");

        // Act
        var result = errorOr.MatchResponse();

        // Assert
        var problemResult = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, problemResult.StatusCode);
    }

    [Fact]
    public void MatchResponse_TwoValueDefault_ThrowsInvalidOperationException()
    {
        // Arrange
        var errorOr = default(ErrorOr<Created, Updated>);

        // Act
        var exception = Record.Exception(() => errorOr.MatchResponse());

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public async Task MatchResponse_AsyncThreeValueThirdCase_MapsThirdCase()
    {
        // Arrange
        var errorOrTask = Task.FromResult<ErrorOr<Created, Updated, string>>("body");

        // Act
        var result = await errorOrTask.MatchResponse();

        // Assert
        var okResult = Assert.IsType<Ok<string>>(result);
        Assert.Equal("body", okResult.Value);
    }

    [Fact]
    public async Task MatchResponse_AsyncFourValueFourthCase_MapsFourthCase()
    {
        // Arrange
        var errorOrTask = Task.FromResult<ErrorOr<Created, Updated, string, Deleted>>(Result.Deleted);

        // Act
        var result = await errorOrTask.MatchResponse();

        // Assert
        Assert.IsType<NoContent>(result);
    }

    [Fact]
    public void HandleFailure_SerializedProblemDetails_WritesErrorTypeAsName()
    {
        // Arrange
        var error = Error.NotFound("Item.NotFound", "Item not found");

        // Act
        var result = Assert.IsType<ProblemHttpResult>(error.HandleFailure());
        var json = System.Text.Json.JsonSerializer.Serialize(result.ProblemDetails, System.Text.Json.JsonSerializerOptions.Web);

        // Assert
        Assert.Contains("""
            "errors":[{"code":"Item.NotFound","description":"Item not found","type":"NotFound","metadata":null}]
            """, json);
    }
}
