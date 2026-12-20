using LogiTrack.Api.Http;
using LogiTrack.Common;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Tests.Http;

public sealed class ToActionResultTests
{
    [Fact]
    public void SuccessfulResultReturnsOk()
    {
        var actionResult = Result.Success().ToActionResult();

        Assert.IsType<OkResult>(actionResult);
    }

    [Fact]
    public void SuccessfulGenericResultReturnsOkWithValue()
    {
        var actionResult = Result<string>.Success("created").ToActionResult();
        var okResult = Assert.IsType<OkObjectResult>(actionResult);

        Assert.Equal("created", okResult.Value);
    }

    [Fact]
    public void SuccessfulGenericResultUsesProvidedAction()
    {
        var actionResult = Result<string>.Success("created")
            .ToActionResult(value => new CreatedResult("/items/1", value));
        var createdResult = Assert.IsType<CreatedResult>(actionResult);

        Assert.Equal("/items/1", createdResult.Location);
        Assert.Equal("created", createdResult.Value);
    }

    [Theory]
    [InlineData(ErrorType.Validation, 400, "Bad Request", "validation.failed")]
    [InlineData(ErrorType.NotFound, 404, "Not Found", "driver.not_found")]
    [InlineData(ErrorType.Conflict, 409, "Conflict", "order.conflict")]
    [InlineData(ErrorType.Forbidden, 403, "Forbidden", "auth.forbidden")]
    public void FailedResultMapsErrorToProblemDetails(
        ErrorType errorType,
        int expectedStatus,
        string expectedTitle,
        string expectedCode)
    {
        var error = CreateError(errorType);
        var actionResult = Result.Failure(error).ToActionResult();
        var objectResult = Assert.IsType<ObjectResult>(actionResult);
        var problemDetails = Assert.IsType<ProblemDetails>(objectResult.Value);

        Assert.Equal(expectedStatus, objectResult.StatusCode);
        Assert.Equal(expectedStatus, problemDetails.Status);
        Assert.Equal(expectedTitle, problemDetails.Title);
        Assert.Equal("The operation failed.", problemDetails.Detail);
        Assert.Equal(expectedCode, problemDetails.Extensions["code"]);
    }

    [Fact]
    public void ValidationFailureAddsErrorsExtension()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["customerName"] = ["Customer name is required."]
        };
        var actionResult = Result.Failure(
            new ValidationError("Request validation failed.", errors)).ToActionResult();
        var problemDetails = Assert.IsType<ProblemDetails>(
            Assert.IsType<ObjectResult>(actionResult).Value);
        var actualErrors = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string[]>>(
            problemDetails.Extensions["errors"]);

        Assert.Equal(errors["customerName"], actualErrors["customerName"]);
        Assert.Equal("validation.failed", problemDetails.Extensions["code"]);
    }

    [Fact]
    public void NonValidationFailureDoesNotAddErrorsExtension()
    {
        var actionResult = Result.Failure(
            Error.NotFound("driver.not_found", "The driver was not found.")).ToActionResult();
        var problemDetails = Assert.IsType<ProblemDetails>(
            Assert.IsType<ObjectResult>(actionResult).Value);

        Assert.False(problemDetails.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public void FailedGenericResultCannotExposeValue()
    {
        var result = Result<string>.Failure(
            Error.NotFound("driver.not_found", "The driver was not found."));

        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    private static Error CreateError(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.Validation => Error.Validation("The operation failed."),
            ErrorType.NotFound => Error.NotFound("driver.not_found", "The operation failed."),
            ErrorType.Conflict => Error.Conflict("order.conflict", "The operation failed."),
            ErrorType.Forbidden => Error.Forbidden("auth.forbidden", "The operation failed."),
            _ => throw new ArgumentOutOfRangeException(nameof(errorType), errorType, null)
        };
}
