namespace LogiTrack.Services;

public interface ICurrentUser
{
    string? Role { get; }

    /// <summary>
    /// Returns null when the driver ID claim is missing or is not a valid GUID.
    /// A Driver without a valid ID must never be treated as unfiltered or authorized for all orders.
    /// </summary>
    Guid? DriverId { get; }
}
