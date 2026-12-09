namespace LogiTrack.Data.Entities;

public class Driver
{
    private Driver()
    {
    }

    public Guid Id { get; private set; }

    public string FullName { get; private set; } = null!;

    public bool IsActive { get; private set; }

    /// <summary>
    /// Firma provisional; RN-01 y RN-06 la reemplazan en la Fase 2
    /// </summary>
    public static Driver Create(string fullName, bool isActive)
    {
        return new Driver
        {
            Id = Guid.CreateVersion7(),
            FullName = fullName,
            IsActive = isActive
        };
    }

    internal static Driver Create(Guid id, string fullName, bool isActive)
    {
        return new Driver
        {
            Id = id,
            FullName = fullName,
            IsActive = isActive
        };
    }
}
