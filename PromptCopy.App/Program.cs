using System;
using System.IO;
using System.Windows.Forms;

namespace PromptCopy.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        NotificationService.Initialize();

        if (args.Length == 0)
        {
            NotificationService.ShowUsage();
            return 1;
        }

        try
        {
            if (IsFlag(args[0], "--install"))
            {
                return HandleInstall();
            }

            if (IsFlag(args[0], "--uninstall"))
            {
                return HandleUninstall();
            }

            var imagePath = ParseImagePath(args);
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                NotificationService.ShowUsage();
                return 1;
            }

            imagePath = imagePath.Trim('"');

            var extractor = new PromptExtractor();
            var result = extractor.Extract(imagePath);

            if (!result.Success || string.IsNullOrWhiteSpace(result.Prompt))
            {
                NotificationService.ShowError(result.ErrorMessage ?? "Unable to extract prompt metadata.");
                return 1;
            }

            ClipboardService.CopyText(result.Prompt);

            NotificationService.ShowPromptCopied(Path.GetFileName(imagePath), result.SourceLabel);

            return 0;
        }
        catch (Exception ex)
        {
            NotificationService.ShowError($"Unexpected error: {ex.Message}");
            return 1;
        }
    }

    private static string? ParseImagePath(string[] args)
    {
        string? imagePath = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (IsFlag(arg, "--file"))
            {
                if (i + 1 >= args.Length)
                {
                    NotificationService.ShowError("Missing file path after --file option.");
                    return null;
                }

                imagePath = args[++i];
                continue;
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                imagePath = arg;
            }
        }

        return imagePath;
    }

    private static int HandleInstall()
    {
        try
        {
            ShellIntegration.Install(Application.ExecutablePath);
            StartMenuShortcutManager.CreateOrUpdate(Application.ExecutablePath);
            NotificationService.ShowInfo("PromptCopy ready",
                "Explorer context menu installed and toast notifications enabled.");
            return 0;
        }
        catch (Exception ex)
        {
            NotificationService.ShowError($"Failed to install context menu entry: {ex.Message}");
            return 1;
        }
    }

    private static int HandleUninstall()
    {
        try
        {
            ShellIntegration.Uninstall();
            StartMenuShortcutManager.Remove();
            NotificationService.ShowInfo("PromptCopy", "Context menu entry removed.");
            return 0;
        }
        catch (Exception ex)
        {
            NotificationService.ShowError($"Failed to uninstall context menu entry: {ex.Message}");
            return 1;
        }
    }

    private static bool IsFlag(string value, string flag) =>
        string.Equals(value, flag, StringComparison.OrdinalIgnoreCase);
}
