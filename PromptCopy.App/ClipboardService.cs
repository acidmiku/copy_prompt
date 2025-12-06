using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PromptCopy.App;

internal static class ClipboardService
{
    private const int MaxAttempts = 5;
    private const int RetryDelayMs = 80;

    public static void CopyText(string text)
    {
        Exception? lastError = null;

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            try
            {
                Clipboard.SetText(text);
                return;
            }
            catch (ExternalException ex)
            {
                lastError = ex;
                Thread.Sleep(RetryDelayMs);
            }
        }

        throw lastError ?? new InvalidOperationException("Failed to copy text to clipboard.");
    }
}

