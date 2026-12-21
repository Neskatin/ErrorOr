namespace SecureHive.ErrorOr.Test;

[TestSubject(typeof(Error))]
public class ErrorTest
{
    [Fact]
    public void Failure_DefaultParameters_ReturnsFailureErrorWithDefaults()
    {
        // Act
        var error = Error.Failure();

        // Assert
        Assert.Equal("General.Failure", error.Code);
        Assert.Equal("A failure has occurred.", error.Description);
        Assert.Equal(ErrorType.Failure, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Failure_CustomParameters_ReturnsFailureErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Failure("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Failure, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Unexpected_DefaultParameters_ReturnsUnexpectedErrorWithDefaults()
    {
        // Act
        var error = Error.Unexpected();

        // Assert
        Assert.Equal("General.Unexpected", error.Code);
        Assert.Equal("An unexpected error has occurred.", error.Description);
        Assert.Equal(ErrorType.Unexpected, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Unexpected_CustomParameters_ReturnsUnexpectedErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Unexpected("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Unexpected, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Validation_DefaultParameters_ReturnsValidationErrorWithDefaults()
    {
        // Act
        var error = Error.Validation();

        // Assert
        Assert.Equal("General.Validation", error.Code);
        Assert.Equal("A validation error has occurred.", error.Description);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Validation_CustomParameters_ReturnsValidationErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Validation("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Conflict_DefaultParameters_ReturnsConflictErrorWithDefaults()
    {
        // Act
        var error = Error.Conflict();

        // Assert
        Assert.Equal("General.Conflict", error.Code);
        Assert.Equal("A conflict error has occurred.", error.Description);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Conflict_CustomParameters_ReturnsConflictErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Conflict("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void NotFound_DefaultParameters_ReturnsNotFoundErrorWithDefaults()
    {
        // Act
        var error = Error.NotFound();

        // Assert
        Assert.Equal("General.NotFound", error.Code);
        Assert.Equal("A 'Not Found' error has occurred.", error.Description);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void NotFound_CustomParameters_ReturnsNotFoundErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.NotFound("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Unauthorized_DefaultParameters_ReturnsUnauthorizedErrorWithDefaults()
    {
        // Act
        var error = Error.Unauthorized();

        // Assert
        Assert.Equal("General.Unauthorized", error.Code);
        Assert.Equal("An 'Unauthorized' error has occurred.", error.Description);
        Assert.Equal(ErrorType.Unauthorized, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Unauthorized_CustomParameters_ReturnsUnauthorizedErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Unauthorized("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Unauthorized, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Forbidden_DefaultParameters_ReturnsForbiddenErrorWithDefaults()
    {
        // Act
        var error = Error.Forbidden();

        // Assert
        Assert.Equal("General.Forbidden", error.Code);
        Assert.Equal("A 'Forbidden' error has occurred.", error.Description);
        Assert.Equal(ErrorType.Forbidden, error.Type);
        Assert.Null(error.Metadata);
    }

    [Fact]
    public void Forbidden_CustomParameters_ReturnsForbiddenErrorWithCustomValues()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };

        // Act
        var error = Error.Forbidden("Custom.Code", "Custom description", metadata);

        // Assert
        Assert.Equal("Custom.Code", error.Code);
        Assert.Equal("Custom description", error.Description);
        Assert.Equal(ErrorType.Forbidden, error.Type);
        Assert.Same(metadata, error.Metadata);
    }

    [Fact]
    public void Equals_SameCodeDescriptionAndType_ReturnsTrue()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Failure("Code", "Desc");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Equals_DifferentCode_ReturnsFalse()
    {
        // Arrange
        var error1 = Error.Failure("Code.A");
        var error2 = Error.Failure("Code.B");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_DifferentDescription_ReturnsFalse()
    {
        // Arrange
        var error1 = Error.Failure(description: "Desc A");
        var error2 = Error.Failure(description: "Desc B");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_DifferentType_ReturnsFalse()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Conflict("Code", "Desc");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_BothWithSameMetadata_ReturnsTrue()
    {
        // Arrange
        var metadata1 = new Dictionary<string, object> { { "key", "value" } };
        var metadata2 = new Dictionary<string, object> { { "key", "value" } };
        var error1 = Error.Failure("Code", "Desc", metadata1);
        var error2 = Error.Failure("Code", "Desc", metadata2);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Equals_BothWithSameMetadataReference_ReturnsTrue()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };
        var error1 = Error.Failure("Code", "Desc", metadata);
        var error2 = Error.Failure("Code", "Desc", metadata);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Equals_DifferentMetadataValues_ReturnsFalse()
    {
        // Arrange
        var metadata1 = new Dictionary<string, object> { { "key", "value1" } };
        var metadata2 = new Dictionary<string, object> { { "key", "value2" } };
        var error1 = Error.Failure("Code", "Desc", metadata1);
        var error2 = Error.Failure("Code", "Desc", metadata2);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_DifferentMetadataKeys_ReturnsFalse()
    {
        // Arrange
        var metadata1 = new Dictionary<string, object> { { "key1", "value" } };
        var metadata2 = new Dictionary<string, object> { { "key2", "value" } };
        var error1 = Error.Failure("Code", "Desc", metadata1);
        var error2 = Error.Failure("Code", "Desc", metadata2);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_DifferentMetadataCount_ReturnsFalse()
    {
        // Arrange
        var metadata1 = new Dictionary<string, object> { { "key1", "value" } };
        var metadata2 = new Dictionary<string, object>
        {
            { "key1", "value" },
            { "key2", "value" }
        };
        var error1 = Error.Failure("Code", "Desc", metadata1);
        var error2 = Error.Failure("Code", "Desc", metadata2);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_OneWithMetadataOneWithout_ReturnsFalse()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };
        var error1 = Error.Failure("Code", "Desc", metadata);
        var error2 = Error.Failure("Code", "Desc");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_OneWithoutMetadataOneWith_ReturnsFalse()
    {
        // Arrange
        var metadata = new Dictionary<string, object> { { "key", "value" } };
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Failure("Code", "Desc", metadata);

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Equals_BothWithNullMetadata_ReturnsTrue()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Failure("Code", "Desc");

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void GetHashCode_EqualErrorsWithoutMetadata_ReturnsSameHashCode()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Failure("Code", "Desc");

        // Act
        var error1HashCode = error1.GetHashCode();
        var error2HashCode = error2.GetHashCode();

        // Assert
        Assert.Equal(error1HashCode, error2HashCode);
    }

    [Fact]
    public void GetHashCode_EqualErrorsWithMetadata_ReturnsSameHashCode()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", "value" } });
        var error2 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", "value" } });

        // Act
        var error1HashCode = error1.GetHashCode();
        var error2HashCode = error2.GetHashCode();

        // Assert
        Assert.Equal(error1HashCode, error2HashCode);
    }

    [Fact]
    public void GetHashCode_DifferentErrors_ReturnsDifferentHashCode()
    {
        // Arrange
        var error1 = Error.Failure("Code.A", "Desc");
        var error2 = Error.Failure("Code.B", "Desc");

        // Act
        var error1HashCode = error1.GetHashCode();
        var error2HashCode = error2.GetHashCode();

        // Assert
        Assert.NotEqual(error1HashCode, error2HashCode);
    }

    [Fact]
    public void GetHashCode_WithAndWithoutMetadata_ReturnsDifferentHashCode()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc");
        var error2 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", "value" } });

        // Act
        var error1HashCode = error1.GetHashCode();
        var error2HashCode = error2.GetHashCode();

        // Assert
        Assert.NotEqual(error1HashCode, error2HashCode);
    }

    [Fact]
    public void GetHashCode_SameMetadataDifferentInsertionOrder_ReturnsSameHashCode()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "a", 1 }, { "b", 2 } });
        var error2 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "b", 2 }, { "a", 1 } });

        // Act
        var error1HashCode = error1.GetHashCode();
        var error2HashCode = error2.GetHashCode();

        // Assert
        Assert.Equal(error1, error2);
        Assert.Equal(error1HashCode, error2HashCode);
    }

    [Fact]
    public void Equals_BothWithNullMetadataValue_ReturnsTrue()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", null! } });
        var error2 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", null! } });

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Equals_OneWithNullMetadataValue_ReturnsFalse()
    {
        // Arrange
        var error1 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", null! } });
        var error2 = Error.Failure("Code", "Desc", new Dictionary<string, object> { { "key", "value" } });

        // Act
        var result = error1.Equals(error2);

        // Assert
        Assert.False(result);
    }
}
