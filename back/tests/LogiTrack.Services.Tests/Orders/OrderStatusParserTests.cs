using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Services.Orders;

namespace LogiTrack.Services.Tests.Orders;

public sealed class OrderStatusParserTests
{
    [Theory]
    [InlineData("7")]
    [InlineData("foo")]
    [InlineData("1")]
    [InlineData("Pending,Assigned")]
    public void Parse_WithInvalidText_ReturnsStatusValidationError(string text)
    {
        var result = OrderStatusParser.Parse(text);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Contains("status", error.Errors.Keys);
    }

    [Theory]
    [InlineData("Assigned")]
    [InlineData("assigned")]
    public void Parse_WithDefinedStatus_ReturnsStatus(string text)
    {
        var result = OrderStatusParser.Parse(text);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Assigned, result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Parse_WithNullOrEmptyText_ReturnsNoFilter(string? text)
    {
        var result = OrderStatusParser.Parse(text);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }
}
