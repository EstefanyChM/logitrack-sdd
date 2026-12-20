namespace LogiTrack.Services.Drivers.Dtos;

public sealed record DriverResponse(Guid Id, string FullName, bool IsActive);
