using System.Collections.ObjectModel;

namespace LogiTrack.Common;

public sealed record ValidationError : Error
{
    public ValidationError(
        string description,
        IReadOnlyDictionary<string, string[]> errors)
        : base("validation.failed", description, ErrorType.Validation)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = new ReadOnlyDictionary<string, string[]>(
            new Dictionary<string, string[]>(errors));
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
