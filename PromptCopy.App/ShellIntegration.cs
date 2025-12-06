using System;
using Microsoft.Win32;

namespace PromptCopy.App;

internal static class ShellIntegration
{
    private const string RegistryPath = @"Software\Classes\SystemFileAssociations\.png\shell\PromptCopy";
    private const string CommandSubKeyName = "command";
    private const string MenuTitle = "Copy Prompt";

    public static void Install(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException("Executable path cannot be empty.", nameof(executablePath));
        }

        using var menuKey = Registry.CurrentUser.CreateSubKey(RegistryPath);
        if (menuKey == null)
        {
            throw new InvalidOperationException("Could not create the registry entry for the context menu.");
        }

        menuKey.SetValue(string.Empty, MenuTitle);
        menuKey.SetValue("Icon", executablePath);

        using var commandKey = menuKey.CreateSubKey(CommandSubKeyName);
        if (commandKey == null)
        {
            throw new InvalidOperationException("Could not create the command registry entry.");
        }

        var command = $"\"{executablePath}\" \"%1\"";
        commandKey.SetValue(string.Empty, command);
    }

    public static void Uninstall()
    {
        Registry.CurrentUser.DeleteSubKeyTree(RegistryPath, false);
    }
}

