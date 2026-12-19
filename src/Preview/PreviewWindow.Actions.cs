using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DesktopHover
{
    public sealed partial class PreviewWindow
    {
        private ContextMenuStrip fileActions;
        private Action<ProcessStartInfo> launchFile = delegate(ProcessStartInfo info)
        {
            using (Process launched = Process.Start(info)) { }
        };
        private Action<Image> writeImage = Clipboard.SetImage;

        private void ShowFileActions()
        {
            if (CurrentPath == null) return;
            if (fileActions != null) fileActions.Dispose();
            var menu = fileActions = new ContextMenuStrip { Font = toolbarFont, AccessibleName = actionsButton.AccessibleName };
            ShortcutField.StyleMenu(menu, scale, false);
            string path = CurrentPath;
            int width = Px(192);
            foreach (string key in new[] { "open_file", "show_explorer", "copy_path", "copy_preview" })
            {
                string action = key;
                string label = key == "open_file" && showingFolder ? LabelFor("Open folder", "Atvērt mapi") :
                    L10n.Text(language, key == "open_file" && MediaFiles.Kind(path) == MediaKind.Text ? "open_text" : key);
                var item = new ToolStripMenuItem(label) { Name = key, AutoSize = false, Height = Px(34) };
                if (key == "copy_preview") item.Enabled = preview != null;
                if (key == "open_file" || key == "show_explorer") item.Enabled = mediaState != "file_unavailable";
                item.Click += delegate { RunFileAction(action, path); };
                width = Math.Max(width, TextRenderer.MeasureText(label, toolbarFont).Width + Px(48));
                menu.Items.Add(item);
            }
            AddViewerTools(menu, path);
            foreach (ToolStripItem item in menu.Items)
                item.Width = Math.Max(width, Px(252));
            UiDrawing.FitMenuRows(menu, actionsButton, scale);
            menu.Show(actionsButton, new Point(actionsButton.Width, actionsButton.Height), ToolStripDropDownDirection.BelowLeft);
        }

        private void RunFileAction(string action, string path)
        {
            if (path == null || !String.Equals(path, CurrentPath, StringComparison.OrdinalIgnoreCase) ||
                !previewSettings.AllowsPreview(path, showingFolder)) return;
            try
            {
                if (action == "copy_path") { writeClipboard(path); return; }
                if (action == "copy_preview")
                {
                    if (preview != null)
                        using (var snapshot = new Bitmap(preview))
                        {
                            if (quarterTurns != 0) snapshot.RotateFlip((RotateFlipType)quarterTurns);
                            writeImage(snapshot);
                        }
                    return;
                }
                if (showingFolder ? !ShellResolver.LocalDirectory(path) : !ShellResolver.Previewable(path)) throw new FileNotFoundException();
                if (action == "show_explorer")
                {
                    launchFile(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                        "/select,\"" + path + "\"") { UseShellExecute = false });
                }
                else if (action == "open_file")
                {
                    // A script's default Windows verb may run it. Always open source as text.
                    if (!showingFolder && MediaFiles.Kind(path) == MediaKind.Text)
                        launchFile(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"),
                            "\"" + path + "\"") { UseShellExecute = false });
                    else launchFile(new ProcessStartInfo(path) { UseShellExecute = true, Verb = "open" });
                }
            }
            catch (Exception error)
            {
                AppLog.PreviewError("Pinned file action", path, error);
                contentTip.Show(L10n.Text(language, action == "copy_path" || action == "copy_preview" ? "copy_busy" : "action_failed"),
                    this, Px(14), Px(48), 2800);
            }
        }
    }
}
