# PromptCopy

PromptCopy is a small Windows utility that reads the positive prompt embedded in PNG
files produced by InvokeAI or ComfyUI. It can register a Windows Explorer context
menu entry so you can right-click a PNG and select **Copy Prompt** to push the text
directly to the clipboard.

## Features
- Detects InvokeAI images by their `Invokeai_metadata` chunk and copies the
  `positive_prompt` field.
- Detects ComfyUI images by parsing the workflow JSON stored in the `Prompt`
  chunk and following the graph to the positive CLIP text node.
- Provides `--install` / `--uninstall` switches for adding or removing the
  Explorer context menu entry for `.png` files and the Start menu shortcut
  needed for toast notifications.
- Replaces modal message boxes with native Windows toast notifications for
  success and error messages.
- Works as a standalone CLI: `PromptCopy.App.exe --file path\to\image.png`.

## Getting Started
1. Restore and build:
   ```powershell
   dotnet build
   ```
2. Publish a release build if you want a standalone executable:
   ```powershell
   dotnet publish .\PromptCopy.App\PromptCopy.App.csproj `
       -c Release -r win-x64 --self-contained false
   ```
3. Run the published `PromptCopy.App.exe --install` once to register the
   Explorer context menu entry for PNG files **and** create the Start Menu
   shortcut that allows Windows toast notifications to appear.

## Usage
- **Install context menu**
  ```powershell
  PromptCopy.App.exe --install
  ```
  Adds a *Copy Prompt* option to the right-click menu for `.png` files.

- **Uninstall context menu**
  ```powershell
  PromptCopy.App.exe --uninstall
  ```

- **Process a single file without installing**
  ```powershell
  PromptCopy.App.exe --file C:\images\my_image.png
  ```

After installation, simply right-click a ComfyUI or InvokeAI PNG in Explorer and
choose **Copy Prompt**. The positive prompt will be copied to your clipboard and
you will see a native Windows notification indicating which generator was
detected. (If toasts do not appear, re-run `--install` to recreate the Start
Menu shortcut and ensure Focus Assist is not suppressing notifications.)

## Development Notes
- Target framework: `net8.0-windows10.0.19041.0`.
- Clipboard operations are retried a few times in case another application locks
  the clipboard.
- Toasts are built with `CommunityToolkit.WinUI.Notifications`. The installer
  path also drops a `PromptCopy.lnk` shortcut under
  `%APPDATA%\Microsoft\Windows\Start Menu\Programs` so that the AppUserModelID
  (`PromptCopy.App`) is recognized by the Windows notification platform.
- Registry keys are written under
  `HKEY_CURRENT_USER\Software\Classes\SystemFileAssociations\.png\shell\PromptCopy`
  so the install/uninstall switches do not require elevated privileges.

