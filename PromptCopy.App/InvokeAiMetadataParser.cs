using System;
using System.Text.Json;

namespace PromptCopy.App;

internal static class InvokeAiMetadataParser
{
    public static string? TryExtractPrompt(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("positive_prompt", out var positiveElement) &&
                positiveElement.ValueKind == JsonValueKind.String)
            {
                return Normalize(positiveElement.GetString());
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.ReplaceLineEndings(Environment.NewLine).Trim();
    }
}

