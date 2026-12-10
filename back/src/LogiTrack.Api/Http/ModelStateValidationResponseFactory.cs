using System.Text.Json;
using LogiTrack.Api.Http;
using LogiTrack.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LogiTrack.Api.Validation;

internal static class ModelStateValidationResponseFactory
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var (key, entry) in context.ModelState)
        {
            if (entry is null || entry.Errors.Count == 0)
            {
                continue;
            }

            var field = NormalizeFieldName(key, entry.Errors);
            if (!errors.TryGetValue(field, out var messages))
            {
                messages = [];
                errors.Add(field, messages);
            }

            messages.AddRange(Enumerable.Repeat("El valor no es válido.", entry.Errors.Count));
        }

        if (errors.Count == 0)
        {
            throw new InvalidOperationException("Invalid model state contains no validation errors.");
        }

        var fieldErrors = errors.ToDictionary(
            item => item.Key,
            item => item.Value.ToArray());

        return Result.Failure(
            new ValidationError("La solicitud no es válida.", fieldErrors)).ToActionResult();
    }

    private static string NormalizeFieldName(
        string key,
        IReadOnlyList<ModelError> modelErrors)
    {
        if (modelErrors.Any(IsMalformedJson))
        {
            return "body";
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            return "body";
        }

        var normalizedKey = key.Trim();
        if (normalizedKey == "$")
        {
            return "body";
        }

        if (normalizedKey.StartsWith("$.", StringComparison.Ordinal))
        {
            normalizedKey = normalizedKey[2..];
        }

        if (normalizedKey.StartsWith("request.", StringComparison.OrdinalIgnoreCase))
        {
            normalizedKey = normalizedKey["request.".Length..];
        }

        var fieldName = normalizedKey
            .Split('.', StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault();

        return string.IsNullOrWhiteSpace(fieldName)
            ? "body"
            : JsonNamingPolicy.CamelCase.ConvertName(fieldName);
    }

    private static bool IsMalformedJson(ModelError error) =>
        error.Exception is JsonException jsonException
        && !jsonException.Message.StartsWith(
            "The JSON value could not be converted to ",
            StringComparison.Ordinal);
}
