using System.Text.Json;
using System.Text.Json.Serialization;

namespace LogiTrack.Api.Http;

public sealed class LettersOnlyEnumJsonConverterFactory(
    JsonStringEnumConverter backgroundConverter) : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        var backgroundEnumConverter = backgroundConverter.CreateConverter(typeToConvert, options);
        var converterType = typeof(LettersOnlyEnumJsonConverter<>).MakeGenericType(typeToConvert);

        return (JsonConverter)(Activator.CreateInstance(converterType, backgroundEnumConverter)
            ?? throw new InvalidOperationException(
                $"Could not create an enum JSON converter for {typeToConvert}."));
    }

    private sealed class LettersOnlyEnumJsonConverter<TEnum>(
        JsonConverter<TEnum> backgroundEnumConverter) : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        public override TEnum Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String
                && reader.GetString() is { } text
                && text.Any(character => !char.IsLetter(character)))
            {
                throw new JsonException(
                    $"The JSON value could not be converted to {typeof(TEnum)}.");
            }

            return backgroundEnumConverter.Read(ref reader, typeToConvert, options);
        }

        public override void Write(
            Utf8JsonWriter writer,
            TEnum value,
            JsonSerializerOptions options) =>
            backgroundEnumConverter.Write(writer, value, options);
    }
}
