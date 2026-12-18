using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void PreviewRules()
        {
            string dir = Directory.CreateDirectory(Path.Combine(output, "rule tests")).FullName;
            string storage = Path.Combine(dir, "preferences.ini");
            File.WriteAllText(storage, "language=lv\r\nvolume_percent=47\r\nanimations_enabled=false\r\n");
            AppSettings value = AppSettings.Load(storage);
            Check(!value.QuietHover && value.HoverEnabled(k => 0) && value.PreferredScreen() == null &&
                value.ExcludedFolders.Length == 0 && value.VolumePercent == 47, "upgrading keeps previous preview behavior");
            string folder = Path.Combine(dir, "Privāti = 2; 3");
            string path = Path.Combine(folder, "child", "image file.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            WriteImage(path, Color.DarkOrange);
            Check(value.SetFolderExcluded(folder, true) && !value.SetFolderExcluded(folder.ToUpperInvariant() + "\\", true),
                "folder rules normalize case and trailing separators");
            Check(!value.Allows(path) && !value.Allows(Path.Combine(folder, "sample.txt")) &&
                value.Allows(Path.Combine(folder + "a", "sample.txt")) && value.Allows(Path.Combine(folder, "..", "visible.png")),
                "folder rules cover descendants without affecting similarly named neighbors");
            Check(!value.SetFolderExcluded("relative", true) && !value.SetFolderExcluded(@"\\host\share", true),
                "nonlocal paths cannot become folder rules");
            var separate = value.Clone();
            separate.SetFolderExcluded(folder, false);
            Check(separate.Allows(path) && !value.Allows(path), "cloning keeps folder lists independent");
            foreach (Keys key in new[] { Keys.Shift, Keys.Control, Keys.Alt })
            {
                value.HoldKey = key;
                int vk = (int)(key == Keys.Shift ? Keys.ShiftKey : key == Keys.Alt ? Keys.Menu : Keys.ControlKey);
                Check(!value.HoverEnabled(k => 0) && value.HoverEnabled(k => k == vk ? short.MinValue : (short)0) &&
                    !value.HoverEnabled(k => 1), "only a held modifier enables preview " + key);
                value.Save(storage);
                var fromDisk = AppSettings.Load(storage);
                Check(fromDisk.HoldKey == key && !fromDisk.Allows(path), "modifier and Unicode folder rule round-trip");
            }
            var at = new Point(300, 300);
            Screen target = Screen.FromPoint(at);
            value.PinnedDisplay = @"\\.\DISPLAY99999";
            Check(value.PreferredScreen() == null, "an unplugged display falls back to the pointer");
            value.PinnedDisplay = "";
            using (var owner = new SettingsWindow(value, false, s => { value = s.Clone(); s.Save(storage); }, null))
            {
                owner.ShowCentered(at); owner.ClientSize = new Size(1000, 780); Pump(80);
                var button = Field<HoverButton>(owner, "rulesButton");
                Check(owner.SettingsViewport.ClientRectangle.Contains(button.Bounds) &&
                    !button.Bounds.IntersectsWith(Field<HoverToggle[]>(owner,"typeToggles")[4].Bounds),
                    "preview rules fit below file types without overlap");
                Snapshot(owner, "settings-19.png");
                button.PerformClick(); Pump(100);
                var rules = Field<PreviewRulesWindow>(owner, "rulesWindow");
                Check(rules.Visible && rules.Text == L10n.Text("lv", "preview_rules") &&
                    target.WorkingArea.Contains(rules.Bounds), "rules open on the same display in the current language");
                var hold = Field<WorksheetPicker>(rules, "hold");
                var displays = Field<WorksheetPicker>(rules, "display");
                var corners = Field<HoverToggle>(rules, "corners");
                Check(corners.Checked && corners.Text == "Noapaļoti stūri" && !corners.Bounds.IntersectsWith(hold.Bounds),
                    "the rounded preview option defaults on and fits above the key selector");
                corners.PerformClick();
                Check(!AppSettings.Load(storage).RoundedCorners && !corners.Checked, "square corners persist immediately");
                corners.PerformClick();
                Check(AppSettings.Load(storage).RoundedCorners && corners.Checked, "round corners persist immediately");
                hold.SelectedIndex = 1;
                Field<HoverToggle>(rules, "quiet").PerformClick();
                displays.SelectedIndex = Array.FindIndex(Screen.AllScreens, s => s.DeviceName == target.DeviceName) + 1;
                var restored = AppSettings.Load(storage);
                Check(restored.QuietHover && restored.HoldKey == Keys.Shift &&
                    restored.PreferredScreen().DeviceName == target.DeviceName && restored.VolumePercent == 47,
                    "rule edits immediately persist without changing volume");
                Field<HoverButton>(rules, "remove").PerformClick();
                Check(value.Allows(path) && File.Exists(path) && !Field<HoverButton>(rules, "remove").Enabled,
                    "removing a rule leaves the folder and original file intact");
                Call(rules,"AddFolder",folder);
                Check(!value.Allows(path) && !AppSettings.Load(storage).Allows(path), "adding a rule updates the saved exclusions");
                Snapshot(rules, "rules-lv.png");
                value.Language = "en"; value.Theme = "light"; owner.UpdateSettings(value); Pump(100);
                Check(rules.Text == "Preview rules" && hold.SelectedIndex == 1 &&
                    Field<ListBox>(rules, "folders").Items.Count == 1, "language and theme changes keep the active rules");
                Snapshot(rules, "rules-en.png");
                rules.Close(); owner.ClientSize = new Size(590, 490);
                owner.SettingsViewport.ScrollControlIntoView(button); Pump(50);
                Check(owner.SettingsViewport.ClientRectangle.Contains(button.Bounds) && !owner.SettingsViewport.HorizontalScroll.Visible,
                    "preview rules remain reachable in a narrow settings window");
            }

            value.Theme = "dark";
            using (var window = new PreviewWindow(true))
            {
                window.Configure(value);
                Check(!window.ShowFile(path, at, Rectangle.Empty) && !window.ShowImage(path, at, Rectangle.Empty),
                    "excluded files cannot enter a preview through the direct APIs");
                value.SetFolderExcluded(folder, false);
                window.Configure(value);
                window.PinFile(new HoverItem { Path = path }, null);
                Until(() => window.HasImage && Field<object>(window, "folderTask") == null, 5000);
                Check(target.WorkingArea.Contains(window.Bounds), "new pinned window respects the chosen monitor");
                PreviewKey(window, Keys.Control | Keys.T);
                Check(window.TopMost && (ExtendedWindowStyle(window.Handle, -20) & 8) != 0, "Ctrl+T sets native topmost state");
                string copied = null;
                Size size = Size.Empty;
                ProcessStartInfo requested = null;
                Set(window, "writeClipboard", (Action<string>)(s => copied = s));
                Set(window, "writeImage", (Action<Image>)(img => size = img.Size));
                Set(window, "launchFile", (Action<ProcessStartInfo>)(start => requested = start));
                PreviewKey(window, Keys.Shift | Keys.F10); Pump(240);
                var menu = Field<ContextMenuStrip>(window, "fileActions");
                Check(menu.Visible && menu.Items.Count == 4 && menu.Items["copy_preview"].Enabled &&
                    target.WorkingArea.Contains(menu.Bounds), "file menu has four actions and fits the target display");
                Snapshot(menu, "file-actions.png");
                menu.Items["copy_path"].PerformClick();
                Check(copied == path, "copy path uses the original file path");
                Call(window, "RunFileAction", "copy_preview", path);
                Check(size == Field<Bitmap>(window, "preview").Size, "image action copies the rendered bitmap");
                Call(window, "RunFileAction", "show_explorer", path);
                Check(Path.GetFileName(requested.FileName) == "explorer.exe" && requested.Arguments == "/select,\"" + path + "\"",
                    "Explorer selects the exact path including spaces and punctuation");
                Call(window, "RunFileAction", "open_file", path);
                Check(requested.UseShellExecute && requested.FileName == path && requested.Verb == "open",
                    "open file delegates the requested image to Windows");
                string script = Path.Combine(Path.GetDirectoryName(path), "script sample.js");
                File.WriteAllText(script, "// Example only");
                window.ShowFile(script, at, Rectangle.Empty);
                Until(() => Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                copied = null;
                Call(window, "RunFileAction", "copy_path", path);
                Check(copied == null && window.TopMost, "an old menu cannot act on a different file and topmost survives navigation");
                Call(window, "RunFileAction", "open_file", script);
                Check(!requested.UseShellExecute && Path.GetFileName(requested.FileName) == "notepad.exe" &&
                    requested.Arguments == "\"" + script + "\"", "source files open as text rather than executing");
                Field<WindowCaptionButton>(window, "actionsButton").PerformClick(); Pump(220);
                menu = Field<ContextMenuStrip>(window, "fileActions");
                Check(!menu.Items["copy_preview"].Enabled && menu.Items["open_file"].Text == "Open in Notepad",
                    "source actions identify the editor and disable bitmap copying");
                menu.Close();
                Field<WindowCaptionButton>(window, "onTopButton").PerformClick();
                Check(!window.TopMost, "pin button clears topmost state");
                value.SetFolderExcluded(folder,true); window.Configure(value);
                Check(!window.Visible && window.CurrentPath == null && Field<object>(window, "folderTask") == null,
                    "excluding the active folder closes its preview and cancels browsing");
            }
            string sound = Path.Combine(dir, "silent.wav"); WriteSilentWav(sound);
            using (var hover = new PreviewWindow())
            using (var pinned = new PreviewWindow(true))
            {
                hover.Configure(value);
                hover.ShowFile(sound, at, Rectangle.Empty);
                Until(() => hover.MediaState == "media_playing", 16000);
                var player = Field<System.Windows.Media.MediaPlayer>(Field<MediaPlayback>(hover,"media"),"player");
                Check(player.Volume == 0, "quiet hover still plays but starts silent");
                value.QuietHover = false; hover.Configure(value);
                Check(Math.Abs(player.Volume - .47) < .001, "disabling quiet mode restores the configured volume live");
                value.QuietHover = true; hover.Configure(value);
                Until(() => hover.PlaybackPosition.TotalMilliseconds > 200, 3000);
                var bookmark = hover.CapturePlayback(); hover.ClearPreview();
                pinned.Configure(value); pinned.PinFile(new HoverItem { Path = sound }, bookmark);
                Until(() => pinned.MediaState == "media_playing", 16000);
                var pinPlayer = Field<System.Windows.Media.MediaPlayer>(Field<MediaPlayback>(pinned,"media"),"player");
                Check(Math.Abs(pinPlayer.Volume - .47) < .001 && pinned.PlaybackPosition.TotalMilliseconds >= 150,
                    "pinning resumes at the saved position and volume");
            }
        }
    }
}
