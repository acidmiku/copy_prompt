namespace PromptCopy.App;

internal sealed class PromptExtractionResult
{
    private PromptExtractionResult(bool success, string? prompt, PromptSource? source, string? errorMessage)
    {
        Success = success;
        Prompt = prompt;
        Source = source;
        ErrorMessage = errorMessage;
    }

    public bool Success { get; }

    public string? Prompt { get; }

    public PromptSource? Source { get; }

    public string? ErrorMessage { get; }

    public string SourceLabel => Source switch
    {
        PromptSource.InvokeAi => "InvokeAI",
        PromptSource.ComfyUi => "ComfyUI",
        _ => "Unknown"
    };

    public static PromptExtractionResult SuccessResult(PromptSource source, string prompt) =>
        new(true, prompt, source, null);

    public static PromptExtractionResult Failure(string message) =>
        new(false, null, null, message);
}

