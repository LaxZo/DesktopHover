using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesktopHover
{
    internal static class PreviewRuleChoices
    {
        internal static readonly Keys[] Modifiers = { Keys.None, Keys.Shift, Keys.Control, Keys.Alt };
        internal static string[] ModifierLabels(string language)
        { return new[] { L10n.Text(language, "automatic_hover"), "Shift", "Ctrl", "Alt" }; }

        internal static string[] DisplayLabels(string language, Screen[] screens)
        {
            var labels = new string[screens.Length + 1];
            labels[0] = L10n.Text(language, "cursor_display");
            for (int i = 0; i < screens.Length; i++)
            {
                var screen = screens[i];
                labels[i + 1] = screen.DeviceName.Replace(@"\\.\", "") + "   ·   " +
                    screen.Bounds.Width + " × " + screen.Bounds.Height;
            }
            return labels;
        }

        internal static int DisplayIndex(string name, Screen[] screens)
        { return 1 + Array.FindIndex(screens, s => String.Equals(s.DeviceName, name, StringComparison.OrdinalIgnoreCase)); }
    }

    internal sealed class PreviewRulesWindow : Form
    {
        private Screen[] displays;
        private readonly Action<Action<AppSettings>> change;
        private readonly float scale;
        private readonly Font body, heading, small;
        private readonly Label title, keyLabel, screenLabel, folderLabel, hint, status;
        private readonly HoverToggle quiet, corners;
        private readonly WorksheetPicker hold, display;
        private readonly ListBox folders;
        private readonly HoverButton add, remove;
        private readonly WindowCaptionButton close;
        private readonly Panel content;
        private bool syncing;
        private AppSettings settings;

        internal PreviewRulesWindow(AppSettings value, Action<Action<AppSettings>> change, float scale)
        {
            this.scale = scale; this.change = change;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false; KeyPreview = true; DoubleBuffered = true;
            body = new Font("Segoe UI", 13 * scale, GraphicsUnit.Pixel);
            heading = new Font("Segoe UI", 17 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            small = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
            Font = body;
            title = Caption(heading);
            title.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); }
            };
            close = new WindowCaptionButton(2) { UiScale = scale };
            close.Click += delegate { Close(); };
            content = new Panel { AutoScroll = true };
            Controls.AddRange(new Control[] { title, close, content });
            quiet = new HoverToggle { Name = "quiet-hover", UiScale = scale };
            corners = new HoverToggle { Name = "rounded-corners", UiScale = scale };
            hold = new WorksheetPicker { Name = "hold-key" };
            display = new WorksheetPicker { Name = "pin-display" };
            hold.SetMetrics(scale, body); display.SetMetrics(scale, body);
            keyLabel = Caption(body); screenLabel = Caption(body);
            folderLabel = Caption(body); hint = Caption(small); status = Caption(small);
            folders = new ListBox { Name = "excluded-folders", IntegralHeight = false, BorderStyle = BorderStyle.None,
                HorizontalScrollbar = true, Font = body, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Px(30) };
            UiDrawing.BindNativeTheme(folders);
            folders.DrawItem += DrawFolder;
            add = new HoverButton { Compact = true, UiScale = scale, Name = "add-folder" };
            remove = new HoverButton { Compact = true, UiScale = scale, Name = "remove-folder" };
            content.Controls.AddRange(new Control[] { quiet, corners, keyLabel, hold, screenLabel, display,
                folderLabel, hint, folders, add, remove, status });
            quiet.Click += delegate { change(s => s.QuietHover = !s.QuietHover); };
            corners.Click += delegate { change(s => s.RoundedCorners = !s.RoundedCorners); };
            hold.SelectedIndexChanged += delegate
            {
                if (syncing || hold.SelectedIndex < 0) return;
                Keys selected = PreviewRuleChoices.Modifiers[hold.SelectedIndex];
                change(s => s.HoldKey = selected);
            };
            display.SelectedIndexChanged += delegate
            {
                if (syncing || display.SelectedIndex < 0) return;
                string selected = display.SelectedIndex == 0 ? "" : displays[display.SelectedIndex - 1].DeviceName;
                change(s => s.PinnedDisplay = selected);
            };
            folders.SelectedIndexChanged += delegate { remove.Enabled = folders.SelectedIndex >= 0; };
            add.Click += delegate
            {
                using (var dialog = new FolderBrowserDialog { Description = T("excluded_folders"), ShowNewFolderButton = false })
                    if (dialog.ShowDialog(this) == DialogResult.OK) AddFolder(dialog.SelectedPath);
            };
            remove.Click += delegate
            {
                string selected = folders.SelectedItem as string;
                if (selected != null) change(s => s.SetFolderExcluded(selected, false));
            };
            Activated += delegate { UpdateSettings(settings); };
            UpdateSettings(value);
        }

        private static Label Caption(Font font)
        { return new Label { Font = font, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }; }
        private int Px(int units) { return (int)Math.Round(units * scale); }
        private string T(string key) { return L10n.Text(settings.Language, key); }

        private void AddFolder(string path)
        {
            var next = settings.Clone();
            if (next.SetFolderExcluded(path, true)) change(s => s.SetFolderExcluded(path, true));
            else if (!Array.Exists(next.ExcludedFolders, item => String.Equals(item.TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                AppNotice.Show(this, T("local_folder"), Text, MessageBoxIcon.Information);
        }

        private void DrawFolder(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= folders.Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Brand.SelectedSurface : Brand.Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, (string)folders.Items[e.Index], body,
                new Rectangle(e.Bounds.X + Px(10), e.Bounds.Y, Math.Max(1, e.Bounds.Width - Px(14)), e.Bounds.Height),
                selected ? Brand.AccentHover : Brand.Text, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        internal void UpdateSettings(AppSettings value)
        {
            settings = value.Clone(); syncing = true;
            try
            {
                WindowBackdrop.Apply(this, settings.Theme);
                Text = AccessibleName = title.Text = T("preview_rules");
                BackColor = content.BackColor = Brand.Background; ForeColor = Brand.Text;
                title.ForeColor = keyLabel.ForeColor = screenLabel.ForeColor = folderLabel.ForeColor = Brand.Text;
                hint.ForeColor = status.ForeColor = Brand.Muted;
                close.AccessibleName = T("close_advanced");
                quiet.Text = quiet.AccessibleName = T("quiet_hover");
                quiet.Detail = quiet.AccessibleDescription = T("quiet_detail");
                quiet.DefaultActionText = T("toggle"); quiet.Checked = settings.QuietHover;
                corners.Text = corners.AccessibleName = T("rounded_corners");
                corners.Detail = corners.AccessibleDescription = T("corners_detail");
                corners.DefaultActionText = T("toggle"); corners.Checked = settings.RoundedCorners;
                keyLabel.Text = hold.AccessibleName = T("hold_key");
                hold.SetChoices(PreviewRuleChoices.ModifierLabels(settings.Language),
                    Math.Max(0, Array.IndexOf(PreviewRuleChoices.Modifiers, settings.HoldKey)));
                screenLabel.Text = display.AccessibleName = T("pin_display");
                displays = Screen.AllScreens;
                display.SetChoices(PreviewRuleChoices.DisplayLabels(settings.Language, displays),
                    PreviewRuleChoices.DisplayIndex(settings.PinnedDisplay, displays));
                hold.RefreshTheme(); display.RefreshTheme();
                folderLabel.Text = folders.AccessibleName = T("excluded_folders");
                hint.Text = folders.AccessibleDescription = T("excluded_detail");
                string selected = folders.SelectedItem as string;
                folders.BackColor = Brand.Surface; folders.ForeColor = Brand.Text;
                UiDrawing.RefreshNativeTheme(folders);
                folders.Items.Clear(); int width = 0;
                foreach (string folder in settings.ExcludedFolders)
                {
                    folders.Items.Add(folder);
                    width = Math.Max(width, TextRenderer.MeasureText(folder, body).Width + Px(26));
                }
                folders.HorizontalExtent = width;
                if (selected != null && folders.Items.Contains(selected)) folders.SelectedItem = selected;
                else if (folders.Items.Count > 0) folders.SelectedIndex = folders.Items.Count - 1;
                add.Text = add.AccessibleName = T("add_folder");
                remove.Text = remove.AccessibleName = T("remove_rule");
                remove.Enabled = folders.SelectedIndex >= 0;
                status.Text = T("autosaved");
                Invalidate(true);
            }
            finally { syncing = false; }
        }

        internal void ShowFor(Form owner)
        {
            Rectangle work = Screen.FromControl(owner).WorkingArea;
            ClientSize = new Size(Math.Min(Px(590), work.Width - Px(24)), Math.Min(Px(548), work.Height - Px(24)));
            Location = new Point(Math.Max(work.Left, Math.Min(work.Right - Width, owner.Left + (owner.Width - Width) / 2)),
                Math.Max(work.Top, Math.Min(work.Bottom - Height, owner.Top + (owner.Height - Height) / 2)));
            title.SetBounds(Px(22), Px(10), Width - Px(84), Px(36));
            close.SetBounds(Width - Px(54), Px(10), Px(38), Px(32));
            content.SetBounds(Px(22), Px(54), Width - Px(44), Height - Px(64));
            int width = content.Width - (content.Height < Px(482) ? SystemInformation.VerticalScrollBarWidth : 0);
            int split = width / 2;
            quiet.SetBounds(0, 0, width, Px(44));
            corners.SetBounds(0, Px(52), width, Px(44));
            keyLabel.SetBounds(0, Px(110), split, Px(32));
            screenLabel.SetBounds(0, Px(154), split, Px(32));
            hold.SetBounds(split, Px(111), width - split, Px(32));
            display.SetBounds(split, Px(155), width - split, Px(32));
            folderLabel.SetBounds(0, Px(204), width, Px(24));
            hint.SetBounds(0, Px(228), width, Px(22));
            folders.SetBounds(0, Px(257), width, Px(132));
            add.SetBounds(0, Px(402), split - Px(4), Px(34));
            remove.SetBounds(split + Px(4), Px(402), width - split - Px(4), Px(34));
            status.SetBounds(0, Px(446), width, Px(26));
            using (var path = Brand.RoundRect(new RectangleF(0, 0, Width, Height), Px(12)))
            { Region = new Region(path); }
            Show(owner);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && !hold.DroppedDown && !display.DroppedDown) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { body.Dispose(); heading.Dispose(); small.Dispose(); }
        }
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
