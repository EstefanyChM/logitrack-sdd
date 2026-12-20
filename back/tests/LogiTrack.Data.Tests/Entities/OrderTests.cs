using LogiTrack.Common;
using LogiTrack.Data.Entities;

namespace LogiTrack.Data.Tests.Entities;

public sealed class OrderTests
{
    [Fact]
    public void CreateAcceptsMaximumValuesTrimsTextAndSetsInitialState()
    {
        var createdAt = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.FromHours(-5));
        var customerName = new string('N', 120);
        var deliveryAddress = new string('A', 250);

        var result = Order.Create(
            $" {customerName} ",
            $" {deliveryAddress} ",
            9_999_999.99m,
            createdAt);

        Assert.True(result.IsSuccess);
        var order = result.Value;
        Assert.Equal(customerName, order.CustomerName);
        Assert.Equal(deliveryAddress, order.DeliveryAddress);
        Assert.Equal(9_999_999.99m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DriverId);
        Assert.Equal(createdAt.ToUniversalTime(), order.CreatedAt);
        Assert.Equal(TimeSpan.Zero, order.CreatedAt.Offset);
        Assert.Equal('7', order.Id.ToString("D")[14]);
    }

    [Fact]
    public void CreateReturnsValidationErrorForEmptyCustomerName()
    {
        var result = Order.Create(string.Empty, "Address", 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "customerName");
    }

    [Fact]
    public void CreateReturnsValidationErrorForWhitespaceCustomerName()
    {
        var result = Order.Create(" \t ", "Address", 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "customerName");
    }

    [Fact]
    public void CreateReturnsValidationErrorForCustomerNameLongerThan120Characters()
    {
        var result = Order.Create(new string('N', 121), "Address", 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "customerName");
    }

    [Fact]
    public void CreateReturnsValidationErrorForNullCustomerName()
    {
        var result = Order.Create(null!, "Address", 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "customerName");
    }

    [Fact]
    public void CreateReturnsValidationErrorForEmptyDeliveryAddress()
    {
        var result = Order.Create("Name", string.Empty, 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "deliveryAddress");
    }

    [Fact]
    public void CreateReturnsValidationErrorForDeliveryAddressLongerThan250Characters()
    {
        var result = Order.Create("Name", new string('A', 251), 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "deliveryAddress");
    }

    [Fact]
    public void CreateReturnsValidationErrorForNullDeliveryAddress()
    {
        var result = Order.Create("Name", null!, 1m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "deliveryAddress");
    }

    [Fact]
    public void CreateReturnsValidationErrorForZeroAmount()
    {
        var result = Order.Create("Name", "Address", 0m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "totalAmount");
    }

    [Fact]
    public void CreateReturnsValidationErrorForNegativeAmount()
    {
        var result = Order.Create("Name", "Address", -0.01m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "totalAmount");
    }

    [Fact]
    public void CreateReturnsValidationErrorForAmountWithThreeDecimalPlaces()
    {
        var result = Order.Create("Name", "Address", 1.234m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "totalAmount");
    }

    [Fact]
    public void CreateReturnsValidationErrorForAmountAboveMaximum()
    {
        var result = Order.Create("Name", "Address", 10_000_000.00m, DateTimeOffset.UtcNow);

        AssertHasValidationError(result, "totalAmount");
    }

    [Fact]
    public void CreateAccumulatesErrorsForAllInvalidFields()
    {
        var result = Order.Create(
            " ",
            new string('A', 251),
            10_000_000.001m,
            DateTimeOffset.UtcNow);

        var error = GetValidationError(result);

        Assert.Equal(3, error.Errors.Count);
        Assert.Contains("customerName", error.Errors.Keys);
        Assert.Contains("deliveryAddress", error.Errors.Keys);
        Assert.Contains("totalAmount", error.Errors.Keys);
        Assert.Equal(2, error.Errors["totalAmount"].Length);
    }

    private static void AssertHasValidationError(Result<Order> result, string field)
    {
        var error = GetValidationError(result);

        Assert.Equal("validation.failed", error.Code);
        Assert.Contains(field, error.Errors.Keys);
        Assert.Single(error.Errors);
    }

    private static ValidationError GetValidationError(Result<Order> result)
    {
        Assert.True(result.IsFailure);
        return Assert.IsType<ValidationError>(result.Error);
    }
}
