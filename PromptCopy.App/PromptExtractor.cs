using System;
using System.Collections.Generic;
using System.IO;

namespace PromptCopy.App;

internal sealed class PromptExtractor
{
    public PromptExtractionResult Extract(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return PromptExtractionResult.Failure("No image path was provided.");
        }

        if (!File.Exists(imagePath))
        {
            return PromptExtractionResult.Failure($"Image not found: {imagePath}");
        }

        IReadOnlyDictionary<string, string> textChunks;

        try
        {
            textChunks = PngTextChunkReader.ReadAllTextChunks(imagePath);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            return PromptExtractionResult.Failure($"Unable to read PNG metadata: {ex.Message}");
        }

        if (textChunks.TryGetValue("Invokeai_metadata", out var invokeMetadata))
        {
            var prompt = InvokeAiMetadataParser.TryExtractPrompt(invokeMetadata);
            if (!string.IsNullOrWhiteSpace(prompt))
            {
                return PromptExtractionResult.SuccessResult(PromptSource.InvokeAi, prompt);
            }
        }

        if (textChunks.TryGetValue("Prompt", out var comfyMetadata))
        {
            var prompt = ComfyUiPromptParser.TryExtractPrompt(comfyMetadata);
            if (!string.IsNullOrWhiteSpace(prompt))
            {
                return PromptExtractionResult.SuccessResult(PromptSource.ComfyUi, prompt);
            }
        }

        if (textChunks.Count == 0)
        {
            return PromptExtractionResult.Failure("The PNG file does not contain any text metadata.");
        }

        return PromptExtractionResult.Failure("No InvokeAI or ComfyUI prompt metadata was found.");
    }
}

