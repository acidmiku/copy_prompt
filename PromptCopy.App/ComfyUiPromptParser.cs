using System;
using System.Text.Json;

namespace PromptCopy.App;

internal static class ComfyUiPromptParser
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
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var node in root.EnumerateObject())
            {
                if (IsKSampler(node.Value, out var positiveReference))
                {
                    var prompt = ResolvePromptFromReference(root, positiveReference);
                    if (!string.IsNullOrWhiteSpace(prompt))
                    {
                        return Normalize(prompt);
                    }
                }
            }

            var metaPrompt = FindTextNode(root, requirePositiveMeta: true);
            if (!string.IsNullOrWhiteSpace(metaPrompt))
            {
                return Normalize(metaPrompt);
            }

            var fallbackPrompt = FindTextNode(root, requirePositiveMeta: false);
            return Normalize(fallbackPrompt);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindTextNode(JsonElement root, bool requirePositiveMeta)
    {
        foreach (var node in root.EnumerateObject())
        {
            var text = TryReadText(node.Value);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (!requirePositiveMeta || IsPositiveNode(node.Value))
            {
                return text;
            }
        }

        return null;
    }

    private static bool IsPositiveNode(JsonElement node)
    {
        if (node.TryGetProperty("_meta", out var metaElement) &&
            metaElement.TryGetProperty("title", out var titleElement))
        {
            var title = titleElement.GetString();
            if (!string.IsNullOrWhiteSpace(title) &&
                title.Contains("positive", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (node.TryGetProperty("class_type", out var classElement))
        {
            var classType = classElement.GetString();
            if (!string.IsNullOrWhiteSpace(classType))
            {
                if (classType.Contains("positive", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(classType, "CLIPTextEncode", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsKSampler(JsonElement node, out JsonElement positiveReference)
    {
        positiveReference = default;
        if (!node.TryGetProperty("class_type", out var classTypeElement) ||
            !string.Equals(classTypeElement.GetString(), "KSampler", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!node.TryGetProperty("inputs", out var inputsElement) ||
            !inputsElement.TryGetProperty("positive", out positiveReference))
        {
            return false;
        }

        return true;
    }

    private static string? ResolvePromptFromReference(JsonElement root, JsonElement reference)
    {
        var nodeId = ExtractNodeId(reference);
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return null;
        }

        if (!root.TryGetProperty(nodeId, out var referencedNode))
        {
            return null;
        }

        return TryReadText(referencedNode);
    }

    private static string? ExtractNodeId(JsonElement reference)
    {
        if (reference.ValueKind == JsonValueKind.Array && reference.GetArrayLength() > 0)
        {
            var first = reference[0];
            return first.ValueKind switch
            {
                JsonValueKind.String => first.GetString(),
                JsonValueKind.Number => first.GetRawText(),
                _ => null
            };
        }

        return null;
    }

    private static string? TryReadText(JsonElement node)
    {
        if (!node.TryGetProperty("inputs", out var inputsElement))
        {
            return null;
        }

        if (!inputsElement.TryGetProperty("text", out var textElement) ||
            textElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = textElement.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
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

