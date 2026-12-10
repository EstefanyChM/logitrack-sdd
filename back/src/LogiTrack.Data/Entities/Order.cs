using LogiTrack.Common;

namespace LogiTrack.Data.Entities;

public class Order
{
    private Order()
    {
    }

    public Guid Id { get; private set; }

    public string CustomerName { get; private set; } = null!;

    public string DeliveryAddress { get; private set; } = null!;

    public decimal TotalAmount { get; private set; }

    public OrderStatus Status { get; private set; }

    public Guid? DriverId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public uint Version { get; private set; }

    public Result StartDelivery()
    {
        if (Status != OrderStatus.Assigned)
        {
            return Result.Failure(
                Error.Conflict(
                    "order.invalid_transition",
                    $"No se puede iniciar la entrega desde el estado {Status}."));
        }

        Status = OrderStatus.InTransit;
        return Result.Success();
    }

    public Result MarkAsDelivered()
    {
        if (Status != OrderStatus.InTransit)
        {
            return Result.Failure(
                Error.Conflict(
                    "order.invalid_transition",
                    $"No se puede completar la entrega desde el estado {Status}."));
        }

        Status = OrderStatus.Delivered;
        return Result.Success();
    }

    public Result AssignDriver(Driver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);

        if (Status is not OrderStatus.Pending and not OrderStatus.Assigned)
        {
            return Result.Failure(
                Error.Conflict("order.assign_not_allowed", "El pedido no admite asignación."));
        }

        if (!driver.IsActive)
        {
            return Result.Failure(
                Error.Conflict("driver.inactive", "El conductor está inactivo."));
        }

        DriverId = driver.Id;
        Status = OrderStatus.Assigned;
        return Result.Success();
    }

    public static Result<Order> Create(
        string customerName,
        string deliveryAddress,
        decimal totalAmount,
        DateTimeOffset createdAt)
    {
        var trimmedCustomerName = customerName?.Trim() ?? string.Empty;
        var trimmedDeliveryAddress = deliveryAddress?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, List<string>>();

        if (trimmedCustomerName.Length == 0)
        {
            AddValidationError(errors, "customerName", "Es obligatorio.");
        }
        else if (trimmedCustomerName.Length > 120)
        {
            AddValidationError(errors, "customerName", "Máximo 120 caracteres.");
        }

        if (trimmedDeliveryAddress.Length == 0)
        {
            AddValidationError(errors, "deliveryAddress", "Es obligatoria.");
        }
        else if (trimmedDeliveryAddress.Length > 250)
        {
            AddValidationError(errors, "deliveryAddress", "Máximo 250 caracteres.");
        }

        if (totalAmount <= 0m)
        {
            AddValidationError(errors, "totalAmount", "Debe ser mayor que cero.");
        }

        if (totalAmount % 0.01m != 0m)
        {
            AddValidationError(errors, "totalAmount", "Máximo dos decimales.");
        }

        if (totalAmount > 9_999_999.99m)
        {
            AddValidationError(errors, "totalAmount", "No puede superar 9999999.99.");
        }

        if (errors.Count > 0)
        {
            var validationErrors = errors.ToDictionary(
                item => item.Key,
                item => item.Value.ToArray());
            return Result<Order>.Failure(
                new ValidationError("Los datos del pedido no son válidos.", validationErrors));
        }

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerName = trimmedCustomerName,
            DeliveryAddress = trimmedDeliveryAddress,
            TotalAmount = totalAmount,
            Status = OrderStatus.Pending,
            DriverId = null,
            CreatedAt = createdAt.ToUniversalTime()
        };

        return Result<Order>.Success(order);
    }

    private static void AddValidationError(
        IDictionary<string, List<string>> errors,
        string field,
        string message)
    {
        if (!errors.TryGetValue(field, out var fieldErrors))
        {
            fieldErrors = [];
            errors.Add(field, fieldErrors);
        }

        fieldErrors.Add(message);
    }
}
