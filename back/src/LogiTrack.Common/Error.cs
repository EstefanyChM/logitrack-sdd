namespace LogiTrack.Common;

public record Error(string Code, string Description, ErrorType Type)
{
    public static Error Validation(string description) =>
        new("validation.failed", description, ErrorType.Validation);

    public static Error NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) =>
        new(code, description, ErrorType.Conflict);

    public static Error Forbidden(string code, string description) =>
        new(code, description, ErrorType.Forbidden);
}
