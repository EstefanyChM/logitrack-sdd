using LogiTrack.Common;

namespace LogiTrack.Api.Tests.Http;

public sealed class ValidationErrorTests
{
    [Fact]
    public void UsesFixedCodeAndValidationTypeAndExposesReadOnlyErrors()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["customerName"] = ["Customer name is required."]
        };

        var error = new ValidationError("Request validation failed.", errors);

        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("Request validation failed.", error.Description);
        Assert.Equal(errors["customerName"], error.Errors["customerName"]);
        Assert.NotSame(errors, error.Errors);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, string[]>)error.Errors).Add("deliveryAddress", ["Required."]));
    }
}
