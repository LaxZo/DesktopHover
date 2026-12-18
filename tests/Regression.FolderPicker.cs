using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static partial class Regression
    {
        private static void PickerPress(Control editor, Keys key)
        {
            InfoTipRestoreGuard.PostMessage(editor.Handle, 0x0100, (IntPtr)key, IntPtr.Zero);
            Pump(75);
        }

        private static void FolderSelection()
        {
            string dir = Directory.CreateDirectory(Path.Combine(output, "picker-" + Guid.NewGuid().ToString("N"))).FullName;
            string first = Path.Combine(dir, "01  Coast & Islands.png");
            string code = Path.Combine(dir, "02  gallery.js");
            string second = Path.Combine(dir, "03  Ābeļdārzs.png");
            string stale = Path.Combine(dir, "04  Ābeļdārzs.txt");
            WriteImage(first, Color.RoyalBlue); WriteImage(second, Color.DarkOrange);
            File.WriteAllText(code, "const gallery = ['Coast', 'Islands'];\r\n");
            File.WriteAllText(stale, "test");
            File.WriteAllText(Path.Combine(dir,"05  Notes.md"), "# Travel");
            File.WriteAllText(Path.Combine(dir,"06  Photos.csv"), "name,year\r\nCoast,2026");
            WriteSilentWav(Path.Combine(dir, "07  Waves.wav"));
            WriteImage(Path.Combine(dir,"excluded.jpg"), Color.Green);
            File.WriteAllText(Path.Combine(dir, "other.unknown"), "test");
            var at = AtDisplay(300, 300);
            var screen = Screen.FromPoint(at);
            var settings = new AppSettings { Language = "en", DisabledExtensions = ".jpg", AnimationsEnabled = false,
                PinnedDisplay = screen.DeviceName };
            using (var window = new PreviewWindow(true))
            {
                window.Configure(settings);
                window.PinFile(new HoverItem { Path = code }, null);
                PreviewKey(window, Keys.Control | Keys.K);
                Until(() => Field<object>(window, "folderTask") == null && Field<object>(window, "textPreview") != null, 6000);
                Pump(130);
                var count = Field<ToolStripLabel>(window, "filePosition");
                var picker = Field<FolderPicker>(window, "filePicker");
                Check(count.IsLink && count.Text == "2 / 7" && count.ToolTipText.Contains("Ctrl+K"),
                    "file counter exposes the search shortcut and keeps only previewable files");
                Check(picker != null && picker.Visible && screen.WorkingArea.Contains(picker.Bounds),
                    "Ctrl+K queued during the folder read opens the picker on the same display");
                var search = Field<HoverSearchBox>(picker, "search");
                var list = Field<ListView>(picker, "list");
                Check(list.VirtualMode && list.VirtualListSize == 7 && list.SelectedIndices.Count == 1 &&
                    list.SelectedIndices[0] == 1 && search.Editor.Focused, "the current file is highlighted and search has focus");
                Snapshot(picker, "picker-en.png");
                Snapshot(window, "pinned-en.png");
                var original = Field<TextPreviewContent>(window, "textPreview");
                InfoTipRestoreGuard.PostMessage(search.Editor.Handle, 0x0102, (IntPtr)'g', IntPtr.Zero);
                Pump(60);
                Check(search.Editor.Text == "g" && list.VirtualListSize == 3, "normal keystrokes filter filenames while the search box has focus");
                settings.VolumePercent=35;
                window.Configure(settings); Pump(40);
                Check(picker.Visible && search.Editor.Text=="g" && list.VirtualListSize==3,
                    "volume changes leave the active folder query intact");
                search.Editor.Text = "ĀBEĻ .PNG"; Pump(60);
                Check(list.VirtualListSize == 1 && list.Items[0].Text == Path.GetFileName(second) &&
                    window.CurrentPath == code, "Unicode name and extension tokens match without previewing while typing");
                search.Editor.Text = ".png"; Pump(55);
                Check(list.VirtualListSize == 2 && list.Items[0].Text == Path.GetFileName(first), "extension search retains folder order");
                PickerPress(search.Editor, Keys.Down);
                Check(list.SelectedIndices[0] == 1 && window.CurrentPath == code, "Down highlights a second result without switching files");
                Snapshot(picker, "picker-filter.png");
                PickerPress(search.Editor, Keys.Escape);
                Check(window.Visible && picker.IsDisposed && Field<FolderPicker>(window, "filePicker") == null &&
                    original == Field<TextPreviewContent>(window, "textPreview"), "Escape dismisses the picker and keeps the loaded preview");
                count.PerformClick(); Pump(60);
                picker = Field<FolderPicker>(window, "filePicker");
                search = Field<HoverSearchBox>(picker, "search"); list = Field<ListView>(picker, "list");
                search.Editor.Text = "#88";
                PickerPress(search.Editor, Keys.Enter);
                Check(picker.Visible && Field<Label>(picker, "empty").Visible && list.VirtualListSize == 0 &&
                    window.CurrentPath == code, "out-of-range positions do not open a different file");
                search.ClearButton.PerformClick(); Pump(30);
                Check(list.Visible && list.SelectedIndices[0] == 1 && search.Editor.Focused, "clear restores the original file and search focus");
                Rectangle bounds = window.Bounds;
                search.Editor.Text = "#3";
                PickerPress(search.Editor, Keys.Enter);
                Until(() => window.HasImage && window.CurrentPath == second, 5000);
                Check(picker.IsDisposed && count.Text == "3 / 7" && window.Bounds == bounds,
                    "numbered selection loads the exact preview and keeps the pinned bounds");
                PreviewKey(window, Keys.Alt | Keys.Left);
                Until(() => window.CurrentPath == code && Field<TextPreviewContent>(window, "textPreview") != null, 5000);
                Check(count.Text == "2 / 7", "arrow browsing resumes from the chosen position");
                settings.Theme = "light"; settings.Language = "lv"; window.Configure(settings);
                count.PerformClick(); Pump(80);
                picker = Field<FolderPicker>(window, "filePicker"); list = Field<ListView>(picker, "list");
                search = Field<HoverSearchBox>(picker, "search");
                Check(picker.AccessibleName == "Faili šajā mapē" && list.BackColor == Brand.Surface && picker.Opacity == 1,
                    "the list uses the Latvian light theme with animations disabled");
                Snapshot(picker, "picker-lv.png");
                search.Editor.Text = "ābeļ"; Pump(40);
                File.Delete(stale);
                PickerPress(search.Editor, Keys.Down);
                PickerPress(search.Editor, Keys.Enter);
                Until(() => Field<object>(window, "folderTask") == null, 5000);
                Check(window.CurrentPath == code && count.Text == "2 / 6", "a missing choice refreshes the count without opening its neighbour");
                count.PerformClick(); picker = Field<FolderPicker>(window, "filePicker");
                settings.SetExtensionDisabled(".png", true); window.Configure(settings);
                Until(() => Field<object>(window, "folderTask") == null, 5000);
                Check(picker.IsDisposed && count.Text == "1 / 4", "changing format filters dismisses the stale list and removes blocked files");
                settings.Theme = "glass"; settings.AnimationsEnabled = true; window.Configure(settings);
                count.PerformClick();
                picker = Field<FolderPicker>(window, "filePicker");
                Check(picker.Visible && picker.Opacity < 1 && Field<ListView>(picker, "list").Visible,
                    "file results fade in together with the menu frame");
                Pump(230); Snapshot(picker, "picker-glass.png");
                Check(picker.Opacity == 1, "the popup reaches full opacity");
                search = Field<HoverSearchBox>(picker, "search");
                search.Editor.Text = ".md";
                File.WriteAllText(Path.Combine(dir, "08  Travel.md"), "# Destinations");
                PickerPress(search.Editor, Keys.F5);
                Until(() => Field<object>(window, "folderTask") == null && Field<FolderPicker>(window, "filePicker") != null, 5000);
                var reopened = Field<FolderPicker>(window, "filePicker");
                Check(picker.IsDisposed && Field<HoverSearchBox>(reopened, "search").Editor.Text == ".md" &&
                    Field<ListView>(reopened, "list").VirtualListSize == 2 && count.Text == "1 / 5",
                    "F5 in search retains the query and includes new folder entries");
                picker = reopened;
                PreviewKey(window, Keys.F5);
                Until(() => Field<object>(window, "folderTask") == null && Field<object>(window, "textPreview") != null, 6000);
                Check(picker.IsDisposed, "refresh invalidates old results");
                count.PerformClick(); picker = Field<FolderPicker>(window, "filePicker");
                settings.SetFolderExcluded(dir, true); window.Configure(settings); Pump(60);
                Check(picker.IsDisposed && !window.Visible && window.CurrentPath == null, "excluding the active folder closes both windows");
            }

            var files = new string[10000];
            for (int i = 0; i < files.Length; i++) files[i] = Path.Combine(dir, "Travel " + (i + 1) + ".png");
            int chosen = -1;
            using (var owner = new Form { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None })
            using (var large = new FolderPicker(files, 9970, "lv", 1.5f, i => chosen = i, q => { }))
            {
                var work = screen.WorkingArea;
                owner.Bounds = new Rectangle(work.Right - 490, work.Bottom - 130, 460, 110);
                owner.Show(); owner.Activate(); Pump(60);
                large.ShowAt(owner, new Rectangle(350, 50, 80, 36), ""); Pump(230);
                var list = Field<ListView>(large, "list");
                var editor = Field<HoverSearchBox>(large, "search").Editor;
                Check(work.Contains(large.Bounds) && large.Bottom < owner.Top + 50 && list.VirtualListSize == 10000 &&
                    list.SelectedIndices[0] == 9970 && list.GetItemRect(9970).IntersectsWith(list.ClientRectangle),
                    "at 150% a large list opens above the anchor and scrolls to the current file");
                Snapshot(large, "picker-150.png");
                PickerPress(editor, Keys.PageDown);
                Check(list.SelectedIndices[0] == 9979, "Page Down advances a full visible page");
                editor.Text = "#10000";
                Check(list.VirtualListSize == 1 && list.Items[0].Text == "Travel 10000.png",
                    "filtering a scrolled virtual list can target its last item");
                editor.Text = "Travel 9999"; Pump(60);
                var rect = list.GetItemRect(0);
                Call(list, "OnMouseClick", new MouseEventArgs(MouseButtons.Left, 1, 50, rect.Top + rect.Height / 2, 0));
                Check(!large.Visible && chosen == 9998, "clicking a filtered result returns its exact unfiltered index");
                owner.Close();
            }
            Brand.SetTheme("dark");
        }
    }
}
