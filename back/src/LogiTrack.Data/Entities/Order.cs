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

    /// <summary>
    /// Firma provisional; RN-01 y RN-06 la reemplazan en la Fase 2
    /// </summary>
    public static Order Create(
        string customerName,
        string deliveryAddress,
        decimal totalAmount,
        OrderStatus status,
        Guid? driverId,
        DateTimeOffset createdAt)
    {
        return new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerName = customerName,
            DeliveryAddress = deliveryAddress,
            TotalAmount = totalAmount,
            Status = status,
            DriverId = driverId,
            CreatedAt = createdAt
        };
    }
}
