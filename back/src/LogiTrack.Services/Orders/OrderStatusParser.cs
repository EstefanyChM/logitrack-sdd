using LogiTrack.Common;
using LogiTrack.Data.Entities;

namespace LogiTrack.Services.Orders;

public static class OrderStatusParser
{
    public static Result<OrderStatus?> Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Result<OrderStatus?>.Success(null);
        }

        if (text.Any(character => !char.IsLetter(character))
            || !Enum.TryParse(text, ignoreCase: true, out OrderStatus status)
            || !Enum.IsDefined(status))
        {
            return Result<OrderStatus?>.Failure(
                new ValidationError(
                    "El estado no es válido.",
                    new Dictionary<string, string[]>
                    {
                        ["status"] = ["El estado no es válido."]
                    }));
        }

        return Result<OrderStatus?>.Success(status);
    }
}
