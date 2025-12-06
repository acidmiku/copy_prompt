using System;
using System.Runtime.InteropServices;
using CommunityToolkit.WinUI.Notifications;
using Windows.UI.Notifications;

namespace PromptCopy.App;

internal static class NotificationService
{
    public const string AppUserModelId = "PromptCopy.App";
    private static bool _appIdApplied;

    public static void Initialize()
    {
        if (!_appIdApplied)
        {
            var hr = SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
            if (hr < 0)
            {
                throw new InvalidOperationException($"Unable to set AppUserModelID. HRESULT: 0x{hr:X8}");
            }

            _appIdApplied = true;
        }
    }

    public static void ShowPromptCopied(string fileName, string sourceLabel)
    {
        var title = "Prompt copied";
        var body = $"{sourceLabel} prompt from {fileName} is on the clipboard.";
        ShowToast(title, body);
    }

    public static void ShowInfo(string title, string message) => ShowToast(title, message);

    public static void ShowUsage()
    {
        const string title = "PromptCopy usage";
        var message = "Use --install to add the Explorer shortcut or run --file <image.png> to copy a prompt.";
        ShowToast(title, message);
    }

    public static void ShowError(string message)
    {
        ShowToast("PromptCopy error", message ?? "Unknown error");
    }

    private static void ShowToast(string title, string message)
    {
        try
        {
            var notifier = TryGetNotifier();
            if (notifier == null)
            {
                return;
            }

            var builder = new ToastContentBuilder()
                .AddText(title)
                .AddText(message);

            var content = builder.GetToastContent();
            var notification = new ToastNotification(content.GetXml())
            {
                ExpirationTime = DateTimeOffset.UtcNow.AddSeconds(10)
            };

            notifier.Show(notification);
        }
        catch
        {
            // Suppress any toast failures; the operation itself has already run.
        }
    }

    private static ToastNotifierCompat? TryGetNotifier()
    {
        try
        {
            var notifier = ToastNotificationManagerCompat.CreateToastNotifier();
            return notifier.Setting == NotificationSetting.Enabled ? notifier : null;
        }
        catch
        {
            return null;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appID);
}

