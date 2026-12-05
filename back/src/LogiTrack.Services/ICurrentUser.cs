namespace LogiTrack.Services;

public interface ICurrentUser
{
    string? Role { get; }

    /// <summary>
    /// A Driver with no driver ID must never be treated as unfiltered or authorized for all orders.
    /// Enforce this rule in the order service when implementing RN-07 in Phase 5.
    /// </summary>
    Guid? DriverId { get; }
}
